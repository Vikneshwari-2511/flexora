import { Component, inject, input, signal, computed } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Helper } from './helper';
import { Emblem } from './illustration';
import { sector, themes } from './industries';
import { Api, problem } from './api';
import { Site, Item, days, socialKeys } from './models';

@Component({
  selector: 'app-storefront',
  imports: [ReactiveFormsModule, Emblem, Helper],
  templateUrl: './storefront.html',
})
export class Storefront {
  site = input.required<Site>();
  items = input.required<Item[]>();
  preview = input(false);
  api = inject(Api);
  tamil = signal(false);
  industry = computed(() => sector(this.site().categoryCode));
  mood = computed(() => themes.findIndex((t) => t.color === this.site().brandColor.toLowerCase()));
  maavu = computed(() => this.industry().code === 'BAKERY' && this.site().template === 'Classic');
  browseBakery(el: HTMLElement, selector: string) {
    el.querySelector(selector)?.scrollIntoView({
      block: 'start',
      behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth',
    });
  }
  sweet = computed(() => this.industry().code === 'BAKERY' && this.site().template === 'Studio');
  counter = computed(() => this.industry().code === 'BAKERY' && this.site().template === 'Market');
  chosen = signal<string | null>(null);
  pick = computed<Item | undefined>(
    () =>
      this.items().find((i) => i.id === this.chosen()) ??
      this.items().find((i) => i.isAvailable) ??
      this.items()[0],
  );
  stepPick(delta: number) {
    const list = this.items();
    if (list.length)
      this.chosen.set(list[(list.indexOf(this.pick()!) + delta + list.length) % list.length].id);
  }
  featured = computed(() => this.items().find((i) => i.isAvailable && i.imageUrl));
  query = signal('');
  menu = computed(() => {
    const term = this.query().trim().toLowerCase();
    return this.sweet() && term
      ? this.items().filter((i) =>
          [i.name, i.description].some((t) => t?.toLowerCase().includes(term)),
        )
      : this.items();
  });
  searchBakes(root: HTMLElement, term: string) {
    this.query.set(term);
    this.browseBakery(root, '.products');
  }
  details = signal(false);
  start() {
    if (this.preview()) return;
    this.details.set(true);
    this.sent.set(false);
    setTimeout(() => document.getElementById('request-date')?.focus());
  }
  days = days;
  tamilDays = ['ஞாயிறு', 'திங்கள்', 'செவ்வாய்', 'புதன்', 'வியாழன்', 'வெள்ளி', 'சனி'];
  light = computed(() => {
    const hex = this.site().brandColor.slice(1);
    const rgb = [0, 2, 4]
      .map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
      .map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
    return rgb[0] * 0.2126 + rgb[1] * 0.7152 + rgb[2] * 0.0722 > 0.179;
  });
  links = socialKeys;
  address = computed(() => {
    const a = this.site().address;
    return a
      ? [a.addressLine, a.city, a.state, a.postalCode, a.country].filter(Boolean).join(', ')
      : '';
  });
  busy = signal(false);
  error = signal('');
  sent = signal(false);
  form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.required],
    phone: '',
    email: ['', Validators.email],
    itemId: '',
    message: '',
    website: '',
    date: '',
    detail: '',
    extra: '',
  });
  ask(item: Item) {
    if (this.preview()) return;
    this.form.controls.itemId.setValue(item.id);
    this.sent.set(false);
    document.getElementById('visitor-name')?.focus();
  }
  async send() {
    if (this.preview() || this.busy()) return;
    this.error.set('');
    this.sent.set(false);
    const { date, detail, extra, ...data } = this.form.getRawValue();
    if (this.details()) {
      const kind = this.industry();
      if (
        date &&
        date <
          new Intl.DateTimeFormat('sv-SE', { timeZone: this.site().timeZone }).format(new Date())
      ) {
        this.error.set('Please choose today or a future date.');
        return;
      }
      if (!date || !String(detail ?? '').trim() || !String(extra ?? '').trim()) {
        this.error.set('Complete the three request fields or choose General enquiry.');
        return;
      }
      if (kind.code === 'RENTAL' && detail < date) {
        this.error.set('Return date must be on or after the rental start.');
        return;
      }
      if (
        (kind.code === 'BAKERY' && (!Number.isInteger(+detail) || +detail < 1)) ||
        (kind.code === 'TRAVEL' && (!Number.isInteger(+extra) || +extra < 1))
      ) {
        this.error.set('Enter a positive whole number.');
        return;
      }
      const values = [date, String(detail), String(extra)];
      data.message = [
        kind.task,
        ...kind.fields.map((label, i) => label + ' · ' + values[i].trim()),
        data.message.trim(),
      ]
        .filter(Boolean)
        .join('\n');
      if (data.message.length > 2000) {
        this.error.set('Shorten your message to fit the request details.');
        return;
      }
    }
    if (
      this.form.invalid ||
      !data.name.trim() ||
      !data.message.trim() ||
      !(data.email.trim() || data.phone.trim())
    ) {
      this.error.set('Enter your name, message and a valid email or phone number.');
      return;
    }
    this.busy.set(true);
    try {
      await this.api.post('public/' + this.site().slug + '/enquiries', {
        ...data,
        itemId: data.itemId || null,
      });
      this.form.reset();
      this.details.set(false);
      this.sent.set(true);
    } catch (e) {
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
    }
  }
}
@Component({
  imports: [Storefront],
  template: ` <section class="wrap public-page">
    @if (site(); as s) {
      <app-storefront [site]="s" [items]="items()" />
    } @else if (error()) {
      <h2>Website unavailable</h2>
      <p role="alert">{{ error() }}</p>
    } @else {
      <p role="status">Opening website…</p>
    }
  </section>`,
})
export class PublicSite {
  api = inject(Api);
  site = signal<Site | null>(null);
  items = signal<Item[]>([]);
  error = signal('');
  constructor() {
    const slug = encodeURIComponent(inject(ActivatedRoute).snapshot.paramMap.get('slug')!);
    const url = 'public/' + slug;
    this.api
      .get<{ site: Site; items: Item[] }>(url + '?includeCatalogue=true')
      .then(({ site: s, items }) => {
        this.items.set(items);
        this.site.set(s);
      })
      .catch((e) =>
        this.error.set(
          e.status === 404 ? 'This business has not published a website here.' : problem(e),
        ),
      );
  }
}

import { Component, inject, input, signal, computed } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Api, problem } from './api';
import { Site, Item, days, socialKeys } from './models';

@Component({
  selector: 'app-storefront',
  imports: [ReactiveFormsModule],
  templateUrl: './storefront.html',
})
export class Storefront {
  site = input.required<Site>();
  items = input.required<Item[]>();
  preview = input(false);
  api = inject(Api);
  tamil = signal(false);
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
    message: ['', Validators.required],
    website: '',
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
    const data = this.form.getRawValue();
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
    this.api.get<{ site: Site; items: Item[] }>(url + '?includeCatalogue=true')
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

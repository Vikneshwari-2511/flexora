import { ArtistMonth } from '../dashboard/artist-month';
import { Component, signal, computed, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api, problem } from '../../core/api/api';
import { sectors, layouts, themes, sector } from '../../core/services/industries';
import { Emblem } from '../../shared/illustration';
import { Storefront } from '../storefront/storefront';
import { Site, Item } from '../../core/models/models';

const counterSample: Item[] = [
  {
    name: 'Fudge brownie',
    description: 'Dark chocolate, sea salt',
    price: 135,
    imageUrl: '/maavu/g_brownies.webp',
  },
  {
    name: 'Chocolate éclair',
    description: 'Choux pastry, cocoa cream, ganache',
    price: 160,
    imageUrl: '/maavu/g_eclair.webp',
  },
  {
    name: 'Fruit tart',
    description: 'Vanilla cream, seasonal fruit, shortcrust',
    price: 185,
    imageUrl: '/maavu/g_tarts.webp',
  },
  {
    name: 'Cheesecake',
    description: 'Cream cheese, biscuit crumb',
    price: 225,
    imageUrl: '/maavu/g_cheesecake.webp',
  },
].map((item, i) => ({
  ...item,
  id: String(i),
  kind: 'Product',
  isAvailable: true,
  isEnabled: true,
}));
interface Listing {
  name: string;
  slug: string;
  category: string;
  brandColor: string;
  code: string;
  headline: string | null;
}
@Component({
  selector: 'app-directory',
  imports: [ArtistMonth, RouterLink, Emblem, Storefront],
  templateUrl: './directory.html',
})
export class Directory {
  route = inject(ActivatedRoute);
  events = signal<
    {
      time: string;
      status: string;
      info: string;
      duration: number;
      buffer: number;
      total: number;
      received: number;
    }[]
  >([]);
  daily = computed(() => this.events().filter((e) => !this.day() || e.time.startsWith(this.day())));
  appointments = computed(() => {
    const rows = this.daily();
    return {
      requested: rows.filter((e) => e.status === 'Requested').length,
      confirmed: rows.filter((e) => e.status === 'Booked').length,
      completed: rows.filter((e) => e.status === 'Completed').length,
      receipts: rows.reduce((sum, e) => sum + e.received, 0),
    };
  });
  formatTime(value: string) {
    return new Date(value).toLocaleString('en-IN', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      hour: 'numeric',
      minute: '2-digit',
    });
  }
  day = signal('');
  duration = 120;
  buffer = 30;
  calendar = computed(() => this.events().map((e) => ({ due: e.time, status: e.status })));
  receipt(i: number, amount: number) {
    const event = this.events()[i];
    if (amount < 1 || amount > event.total - event.received)
      return this.log('Enter an amount within the remaining balance.');
    this.events.update((rows) =>
      rows.map((r, j) => (i === j ? { ...r, received: r.received + amount } : r)),
    );
    this.paid.update((v) => v + amount);
    this.log('Demo receipt ₹' + amount);
  }
  offer(time: string) {
    if (
      !time ||
      Date.parse(time) <= Date.now() ||
      this.duration < 15 ||
      this.duration > 720 ||
      this.buffer < 0 ||
      this.buffer > 360 ||
      this.events().some(
        (e) =>
          e.status !== 'Cancelled' &&
          Date.parse(e.time) < Date.parse(time) + (this.duration + this.buffer) * 60000 &&
          Date.parse(time) < Date.parse(e.time) + (e.duration + e.buffer) * 60000,
      )
    )
      return this.log('Choose a future time without overlapping makeup or travel.');
    this.events.update((a) =>
      [
        ...a,
        {
          time,
          status: 'Open',
          info: '',
          duration: this.duration,
          buffer: this.buffer,
          total: 0,
          received: 0,
        },
      ].sort((a, b) => a.time.localeCompare(b.time)),
    );
    this.log('Offered ' + time);
  }
  updateEvent(n: number, status: string, info?: string) {
    this.events.update((a) =>
      a.map((e, i) => (i === n ? { ...e, status, info: info ?? e.info } : e)),
    );
    this.log(status + ' · ' + this.events()[n].time);
  }
  reserve(n: string, venue: string, ceremony: string, product: string) {
    if (!n || this.events()[+n]?.status !== 'Open' || !venue.trim() || !ceremony.trim())
      return this.log('Choose a slot and enter venue, ceremony and ready-by time.');
    this.events.update((rows) =>
      rows.map((e, i) => (i === +n ? { ...e, total: this.items()[+product].price ?? 500 } : e)),
    );
    this.updateEvent(+n, 'Requested', [this.items()[+product].name, venue, ceremony].join(' · '));
  }
  toTop() {
    window.scrollTo(0, 0);
  }
  tour = !!this.route.snapshot.paramMap.get('code');
  level = signal(2);
  owner = signal(false);
  paid = signal(0);
  done = signal(0);
  notice = signal('');
  title = signal('');
  line = signal('');
  images = signal<string[]>([]);
  requests = signal<string[]>([]);
  history = signal<string[]>([]);
  log(text: string) {
    this.notice.set(text);
    this.history.update((a) => [text, ...a]);
  }
  ask(n: number, date: string, msg: string, channel: string) {
    const text = channel + ' · ' + this.items()[n].name + ' ' + date + ' ' + msg.trim();
    this.requests.update((a) => [text, ...a]);
    this.log('Added to demo inbox · ' + text);
  }
  pay(n: number) {
    const i = this.items()[n],
      amount = i.price ?? 500;
    this.paid.update((v) => v + amount);
    this.log('Demo payment · ' + i.name + ' · ₹' + amount);
  }
  finish(n: number) {
    this.log('Completed · ' + this.requests()[n]);
    this.requests.update((a) => a.filter((_, i) => i !== n));
    this.done.update((v) => v + 1);
  }
  rename(name: string, line: string) {
    this.title.set(name.trim());
    this.line.set(line.trim());
    this.owner.set(false);
    this.log('Preview updated');
  }
  photos(e: Event) {
    for (const file of Array.from((e.target as HTMLInputElement).files ?? [])) {
      if (['image/png', 'image/webp', 'image/jpeg'].includes(file.type))
        this.images.update((a) => [...a, URL.createObjectURL(file)]);
    }
  }
  release() {
    this.images().forEach((url) => URL.revokeObjectURL(url));
    this.images.set([]);
  }
  view = computed(() => ({
    ...this.sample(),
    name: this.title() || this.sample().name,
    headline: this.line() || this.sample().headline,
    galleryUrls: this.images(),
  }));
  groups = computed(() =>
    this.sectors
      .map((s) => ({ s, entries: this.listing().filter((b) => b.code === s.code) }))
      .filter((g) => g.entries.length),
  );
  api = inject(Api);
  sectors = sectors;
  themes = themes;
  designs = layouts;
  sector = sector;
  category = signal('');
  preview = signal(false);
  selected = computed(() => sector(this.designCode() || this.category() || this.sectors[0].code));
  shape = signal(0);
  palette = signal(4);
  listing = signal<Listing[]>([]);
  busy = signal(false);
  error = signal('');
  more = signal(false);
  page = signal(1);
  term = '';
  sequence = 0;
  timer?: ReturnType<typeof setTimeout>;
  search(value: string) {
    this.term = value;
    this.sequence++;
    clearTimeout(this.timer);
    this.timer = setTimeout(() => void this.load(), 300);
  }
  ngOnDestroy() {
    this.release();
    clearTimeout(this.timer);
  }
  sample = computed<Site>(() => {
    const s = this.selected(),
      crumb = s.code === 'BAKERY' && this.shape() === 2,
      sweet = s.code === 'BAKERY' && this.shape() === 1,
      t = themes[this.palette()];
    return {
      name: crumb ? 'Crumb & Co.' : s.code === 'BAKERY' && !this.shape() ? 'maavu' : s.sample,
      category: s.label,
      categoryCode: s.code,
      slug: 'example',
      headline: crumb
        ? 'The pastry counter'
        : s.code === 'BAKERY' && !this.shape()
          ? 'baked before the city wakes.'
          : sweet
            ? 'Little cakes, big smiles.'
            : s.line,
      brandColor: t.color,
      headingFont: sweet ? 'Modern' : t.font,
      template: layouts[this.shape()],
      galleryUrls: [],
      workingHours: [],
      timeZone: 'Asia/Kolkata',
      tamilHeadline: null,
      tamilDescription: null,
      bannerUrl: null,
      logoUrl: null,
      description:
        s.code === 'BAKERY' && !this.shape()
          ? 'Breads, pastries and celebration cakes, baked in small batches from 5 am, every day in Chennai.'
          : sweet
            ? 'Cupcakes, buttery pastries and cookies, baked in small batches. Pick your favourite for collection.'
            : null,
      email: null,
      phone: null,
      whatsAppNumber: null,
      whatsAppUrl: null,
      address: null,
      socialLinks: null,
    };
  });
  items = computed<Item[]>(() =>
    this.selected().code === 'BAKERY' && this.shape() === 2
      ? counterSample
      : this.selected().examples.map((name, i) => ({
          name:
            this.selected().code === 'BAKERY'
              ? [
                  this.shape() === 1 ? 'Cupcakes' : 'Strawberry cake',
                  'Butter croissant',
                  'Chocolate chunk cookie',
                ][i]
              : name,
          id: String(i),
          kind: this.selected().service ? 'Service' : 'Product',
          isEnabled: true,
          isAvailable: true,
          description: null,
          imageUrl:
            this.selected().code === 'BAKERY'
              ? '/maavu/' +
                [this.shape() === 1 ? 'g_cupcakes' : 'p_strawcake', 'p_croissant', 'p_chunk'][i] +
                '.webp'
              : null,
          price:
            this.selected().code === 'BAKERY'
              ? [this.shape() === 1 ? 125 : 850, 140, 95][i]
              : this.selected().code === 'BRIDAL'
                ? [12000, 8500, 2500][i]
                : null,
        })),
  );
  constructor() {
    if (this.tour) {
      this.route.paramMap.subscribe((params) => {
        const item = sector(params.get('code') ?? 'OTHER');
        this.designCode.set(item.code);
        this.preview.set(true);
        this.owner.set(false);
        this.release();
        this.day.set('');
        this.events.set([]);
        if (item.code === 'BRIDAL') {
          const day = new Date();
          day.setDate(day.getDate() + 7);
          const stamp = new Intl.DateTimeFormat('sv-SE').format(day);
          this.offer(stamp + 'T05:00');
          this.offer(stamp + 'T15:00');
        }
        this.requests.set(['Sample · ' + item.examples[0]]);
        this.done.set(0);
        this.paid.set(0);
        this.title.set('');
        this.line.set('');
        this.notice.set('');
        this.history.set([]);
      });
      return;
    }
    void this.load();
  }
  async load(page = 1) {
    clearTimeout(this.timer);
    const seq = ++this.sequence;
    this.error.set('');
    this.busy.set(true);
    this.listing.set([]);
    this.more.set(false);
    try {
      const query = new URLSearchParams({
        category: this.category(),
        search: this.term.trim(),
        page: String(page),
      });
      const data = await this.api.get<{ items: Listing[]; more: boolean }>('directory?' + query);
      if (seq === this.sequence) {
        this.listing.set(data.items);
        this.more.set(data.more);
        this.page.set(page);
      }
    } catch (e) {
      if (seq === this.sequence) this.error.set(problem(e));
    } finally {
      if (seq === this.sequence) this.busy.set(false);
    }
  }
  designCode = signal('');
  openDesign(code: string) {
    this.designCode.set(code);
    this.shape.set(0);
    this.palette.set(0);
    this.preview.set(true);
    requestAnimationFrame(() => {
      const gallery = document.getElementById('designs');
      gallery?.focus({ preventScroll: true });
      gallery?.scrollIntoView({ block: 'start' });
    });
  }
  choose(code: string) {
    this.category.set(code);
    this.designCode.set(code);
    if (!code) this.term = '';
    this.preview.set(false);
    void this.load();
  }
}

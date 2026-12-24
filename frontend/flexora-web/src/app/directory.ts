import { Component, signal, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, problem } from './api';
import { sectors, layouts, themes, sector } from './industries';
import { Emblem } from './illustration';
import { Storefront } from './storefront';
import { Site, Item } from './models';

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
  imports: [RouterLink, Emblem, Storefront],
  templateUrl: './directory.html',
})
export class Directory {
  api = inject(Api);
  sectors = sectors;
  themes = themes;
  designs = layouts;
  sector = sector;
  category = signal('');
  preview = signal(false);
  selected = computed(() => sector(this.category() || 'BAKERY'));
  shape = signal(0);
  palette = signal(4);
  listing = signal<Listing[]>([]);
  busy = signal(false);
  error = signal('');
  more = signal(false);
  page = signal(1);
  term = '';
  sequence = 0;
  sample = computed<Site>(() => {
    const s = this.selected(),
      sweet = s.code === 'BAKERY' && this.shape() === 1,
      t = themes[this.palette()];
    return {
      name: s.code === 'BAKERY' && !this.shape() ? 'maavu' : s.sample,
      category: s.label,
      categoryCode: s.code,
      slug: 'example',
      headline:
        s.code === 'BAKERY' && !this.shape()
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
    this.selected().examples.map((name, i) => ({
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
        this.selected().code === 'BAKERY' ? [this.shape() === 1 ? 125 : 850, 140, 95][i] : null,
    })),
  );
  constructor() {
    void this.load();
  }
  async load(page = 1) {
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
  choose(code: string) {
    this.category.set(code);
    this.term = '';
    this.preview.set(false);
    void this.load();
  }
}

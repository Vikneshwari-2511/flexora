import { Workspace } from './workspace';
import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Api, Business, Feature, Plan, problem } from '../../core/api/api';

interface Quote {
  preview: {
    newAmount: number;
    currentAmount: number;
    items: { featureName: string; unitPrice: number; changeType: number }[];
  };
  token: string;
}
@Component({ imports: [ReactiveFormsModule, Workspace], templateUrl: './studio.html' })
export class Studio {
  api = inject(Api);
  locked = signal(false);
  rename(name: string) {
    const business = { ...this.active()!, name };
    this.active.set(business);
    this.businesses.update((list) => list.map((x) => (x.id === business.id ? business : x)));
  }
  busy = signal(false);
  error = signal('');
  notice = signal('');
  businesses = signal<Business[]>([]);
  categories = signal<{ id: string; name: string }[]>([]);
  active = signal<Business | null>(null);
  creating = signal(false);
  plan = signal<Plan | null>(null);
  features = signal<Feature[]>([]);
  quote = signal<Quote | null>(null);
  selected = signal<string[]>([]);
  chosen = computed(() => this.features().filter((f) => this.selected().includes(f.code)));
  form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/.*\S.*/)],
    }),
    slug: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/)],
    }),
    categoryId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  constructor() {
    void this.load();
  }
  async run(work: () => Promise<void>) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    try {
      await work();
    } catch (e) {
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
    }
  }
  load() {
    return this.run(async () => {
      const [list, cats] = await Promise.all([
        this.api.get<Business[]>('business'),
        this.api.get<{ id: string; name: string }[]>('business/categories'),
      ]);
      this.categories.set(cats);
      this.businesses.set(list);
      this.creating.set(!list.length);
      if (list.length) await this.open(list[0]);
    });
  }
  suggest() {
    const { name, slug } = this.form.controls;
    if (!slug.dirty)
      slug.setValue(
        name.value
          .toLowerCase()
          .replace(/[^a-z0-9]+/g, '-')
          .replace(/^-|-$/g, '')
          .slice(0, 100),
      );
  }
  create() {
    return this.run(async () => {
      if (this.form.invalid) {
        this.error.set('Enter a business name, category and a valid lowercase website address.');
        return;
      }
      const result = await this.api.post<Business>('business', this.form.getRawValue());
      const business = { ...result, role: 'Owner' };
      this.businesses.update((list) => [...list, business]);
      this.form.reset();
      await this.open(business);
    });
  }
  switch(id: string) {
    const b = this.businesses().find((x) => x.id === id);
    if (b) void this.run(() => this.open(b));
  }
  async open(b: Business) {
    this.locked.set(false);
    this.creating.set(false);
    this.active.set(b);
    this.plan.set(null);
    this.quote.set(null);
    const [plan, features] = await Promise.all([
      this.api.get<Plan>('subscriptions/' + b.id),
      this.api.get<Feature[]>('subscriptions/catalogue'),
    ]);
    this.features.set(features.filter(f=>f.code!=='EXTENDED_GALLERY'));
    this.plan.set(plan);
    this.selected.set(plan.items?.length ? plan.items.map((i) => i.code).filter(c=>c!=='EXTENDED_GALLERY') : ['WEBSITE']);
  }
  package(level:number, category:string){
 this.quote.set(null);this.notice.set('');
 this.selected.set(['WEBSITE',...(level>=2?['ONLINE_PAYMENT']:[]),...(level>=3?['ADVANCED_ADMIN']:[]),...(level===3 && category==='BRIDAL'?['APPOINTMENT_BOOKING']:[])]);
 }
 toggle(code: string) {
    this.quote.set(null);
    this.notice.set('');
    this.selected.update((list) =>
      list.includes(code) ? list.filter((c) => c !== code) : [...list, code],
    );
  }
  cancelPlan() {
    const business = this.active();
    const lastChangedAt = this.plan()?.lastChangedAt;
    if (!business || !lastChangedAt || this.locked() || this.busy()) return;
    if (!window.confirm(
      'Cancel the subscription for ' + business.name +
      '? Public access stops immediately. Your content and enquiries will be kept.',
    )) return;
    return this.run(async () => {
      this.quote.set(null);
      await this.api.post('subscriptions/' + business.id + '/cancel', { lastChangedAt });
      await this.open(business);
      this.notice.set('Subscription cancelled. Your site is offline and your data is saved.');
    });
  }
  preview() {
    return this.run(async () => {
      this.quote.set(null);
      this.quote.set(
        await this.api.post<Quote>('subscriptions/' + this.active()!.id + '/preview', {
          codes: this.selected(),
        }),
      );
    });
  }
  confirm() {
    return this.run(async () => {
      const b = this.active()!,
        token = this.quote()!.token;
      this.quote.set(null);
      await this.api.post('subscriptions/' + b.id + '/confirm', { codes: this.selected(), token });
      await this.open(b);
      this.notice.set('Plan saved. No payment was taken.');
    });
  }
}

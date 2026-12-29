import { bridalGroups, serviceGroup } from '../../core/services/bridal-services';
import { Component, inject, input, output, signal, computed } from '@angular/core';
import {
  FormsModule,
  ReactiveFormsModule,
  NonNullableFormBuilder,
  Validators,
  FormControl,
} from '@angular/forms';

import { Api, Business, Plan, problem } from '../../core/api/api';
import { Profile, Catalogue, Item, Inbox } from '../../core/models/models';
import { sector } from '../../core/services/industries';
import { Emblem } from '../../shared/illustration';
import { Tools } from './tools';
import { Editor } from './editor';
import { Designer } from './designer';
@Component({
  selector: 'app-workspace',
  imports: [Tools,Editor, Designer, Emblem, ReactiveFormsModule, FormsModule],
  templateUrl: './workspace.html',
})
export class Workspace {
  api = inject(Api);
  business = input.required<Business>();
  plan = input.required<Plan>();
  categories = input.required<{ id: string; name: string }[]>();
  navigated = output<void>();
  renamed = output<string>();
  locked = output<boolean>();
  busy = signal(false);
  error = signal('');
  notice = signal('');
  tabs = [
    'Overview',
    'Business profile',
    'Media',
    'Catalogue',
    'Enquiries',
    'Website',
    'Business tools',
    'Subscription',
    'Export data',
  ];
  tab = signal('Overview');
  industry = computed(() => sector(this.profile()?.content.categoryCode));
  openRequests() {
    this.go('Enquiries', 'New');
  }
  bridalGroups = bridalGroups;
  group = signal('Makeup');
  hasService(group: string, name: string) {
    return this.catalogue().items.some(i => i.name === name || i.name === group + ' · ' + name);
  }
  pickService(group: string, name: string) {
    this.suggestItem(name);
    this.group.set(group);
    this.item.controls.price.reset(null);
  }
  suggestItem(name: string) {
    this.edit();
    this.item.controls.name.setValue(name);
  }
  replyText(name: string, item: string | null) {
    const s = this.industry();
    return (
      'Hi ' +
      name +
      ', thank you for contacting ' +
      this.business().name +
      (item ? ' about ' + item : '') +
      '. Could you confirm ' +
      s.fields.join(', ').toLowerCase() +
      '?'
    );
  }
  async copyReply(name: string, item: string | null) {
    this.error.set('');
    try {
      await navigator.clipboard.writeText(this.replyText(name, item));
      this.notice.set('Reply copied. Review it before sending.');
    } catch {
      this.error.set('Copy the reply text manually.');
    }
  }
  profile = signal<Profile | null>(null);
  catalogue = signal<Catalogue>({ items: [], limit: 0 });
  inbox = signal<Inbox>({ items: [], total: 0, page: 1, size: 10 });
  filter = signal('');
  statuses = ['New', 'Contacted', 'Converted', 'Closed'];
  root = computed(() => 'business/' + this.business().id);
  live = computed(() => !!this.profile()?.isPublished && !!this.profile()?.websiteEnabled);
  visible = computed(() =>
    this.catalogue()
      .items.filter((i) => i.isEnabled)
      .slice(0, this.catalogue().limit),
  );
  preview = computed(() => {
    const p = this.profile()!;
    return { ...p.content, galleryUrls: p.content.galleryUrls.slice(0, p.galleryLimit) };
  });
  editing = signal<string | null>(null);
  fb = inject(NonNullableFormBuilder);
  item = this.fb.group({
    name: ['', Validators.required],
    kind: 'Product',
    price: new FormControl<number | null>(null, Validators.min(0)),
    description: '',
    isEnabled: true,
    isAvailable: true,
  });
  timestamp(utc: string) {
    return new Date(utc).toLocaleString('en-IN', { dateStyle: 'medium', timeStyle: 'short' });
  }
  ngOnInit() {
    if (this.business().role !== 'Owner' || ['None', 'Cancelled'].includes(this.plan().status))
      this.tab.set('Subscription');
    if (this.business().role === 'Owner') void this.reload();
  }
  async run(work: () => Promise<void>, ok = '') {
    if (this.busy()) return;
    this.busy.set(true);
    this.locked.emit(true);
    this.error.set('');
    this.notice.set('');
    try {
      await work();
      this.notice.set(ok);
    } catch (e) {
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
      this.locked.emit(false);
    }
  }
  async refresh() {
    const { profile: p, catalogue: c } = await this.api.get<{
      profile: Profile;
      catalogue: Catalogue;
    }>(this.root() + '/profile?includeCatalogue=true');
    this.profile.set(p);
    this.catalogue.set(c);
    if (p.content.name !== this.business().name) this.renamed.emit(p.content.name);
  }
  async messages(page = 1, status = this.filter()) {
    const data = await this.api.get<Inbox>(
      'enquiries/' + this.business().id + '?size=10&page=' + page + '&status=' + status,
    );
    this.filter.set(status);
    this.inbox.set(data);
  }
  reload() {
    return this.run(async () => {
      await Promise.all([this.refresh(), this.messages(1, '')]);
    });
  }
  download(file: string) {
    const business = this.business();
    void this.run(async () => {
      const data = await this.api.download('business/' + business.id + '/profile/export/' + file);
      const type = file.endsWith('.json') ? 'application/json' : 'text/csv';
      if (!data.size || !data.type.startsWith(type)) throw new Error('Unexpected export response');
      const url = URL.createObjectURL(data);
      const link = document.createElement('a');
      link.href = url;
      link.download = file;
      link.click();
      setTimeout(() => URL.revokeObjectURL(url), 30000);
    });
  }
  go(tab: string, status = '') {
    if (this.busy()) return;
    if (tab === this.tab()) return;
    if (this.dirty() && !window.confirm('Discard unsaved design changes?')) return;
    this.dirty.set(false);
    this.tab.set(tab);
    this.navigated.emit();
    this.error.set('');
    this.notice.set('');
    this.editing.set(null);
    if (tab === 'Enquiries' || tab === 'Overview') void this.run(() => this.messages(1, status));
  }
  save(data: object) {
    void this.run(async () => {
      await this.api.write('PUT', this.root() + '/profile', data);
      await this.refresh();
    }, 'Profile saved.');
  }
  dirty = signal(false);
  saveDesign(data: object) {
    void this.run(async () => {
      await this.api.write('PUT', this.root() + '/profile/design', data);
      await this.refresh();
      this.dirty.set(false);
    }, 'Design saved.');
  }
  publish() {
    const removing = this.profile()!.isPublished;
    if (
      !window.confirm(
        removing
          ? 'Hide this site from visitors?'
          : 'Publish your business details, contact information, photos and enabled items?',
      )
    )
      return;
    void this.run(
      async () => {
        await this.api.post(this.root() + '/profile/' + (removing ? 'unpublish' : 'publish'));
        await this.refresh();
      },
      removing ? 'Website unpublished.' : 'Website published.',
    );
  }
  upload(input: HTMLInputElement, path: string) {
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    if (file.size > 5242880) {
      this.error.set('Choose an image up to 5 MiB.');
      return;
    }
    const data = new FormData();
    data.append('file', file);
    void this.run(async () => {
      await this.api.post(this.root() + path, data);
      await this.refresh();
    }, 'Image saved.');
  }
  remove(path: string, label: string) {
    if (!window.confirm('Permanently delete ' + label + '?')) return;
    void this.run(async () => {
      await this.api.write('DELETE', this.root() + path);
      await this.refresh();
      this.editing.set(null);
    }, 'Removed.');
  }
  edit(i?: Item) {
    this.item.reset({ kind: this.industry().service ? 'Service' : 'Product' });
    if (i) this.item.patchValue({ ...i, description: i.description ?? '' });
    if (this.industry().code === 'BRIDAL') {
      const group = i ? serviceGroup(i.name) : 'Makeup';
      this.group.set(group);
      if (i?.name.startsWith(group + ' · ')) this.item.controls.name.setValue(i.name.slice(group.length + 3));
    }
    this.editing.set(i?.id ?? 'new');
  }
  saveItem() {
    if (this.item.invalid) {
      this.error.set('Check the item name and price.');
      return;
    }
    const payload = this.item.getRawValue();
    if (this.industry().code === 'BRIDAL') {
      const name = payload.name.trim();
      if (!name || payload.price == null || payload.price < 0) {
        this.error.set('Enter a service name and a price in rupees.');
        return;
      }
      payload.name = this.group() === 'Other' ? name : this.group() + ' · ' + name;
      if (payload.name.length > 150) {
        this.error.set('Shorten the service name to fit the category.');
        return;
      }
    }
    const id = this.editing(),
      add = id === 'new';
    void this.run(async () => {
      await this.api.write(
        add ? 'POST' : 'PUT',
        this.root() + '/catalogue' + (add ? '' : '/' + id),
        payload,
      );
      this.editing.set(null);
      await this.refresh();
    }, 'Item saved.');
  }
  runFilter(s: string) {
    void this.run(() => this.messages(1, s));
  }
  page(n: number) {
    void this.run(() => this.messages(this.inbox().page + n));
  }
  status(id: string, value: string) {
    void this.run(async () => {
      await this.api.write('PATCH', 'enquiries/' + this.business().id + '/' + id + '/status', {
        status: value,
      });
      await this.messages(1);
    }, 'Enquiry updated.');
  }
}

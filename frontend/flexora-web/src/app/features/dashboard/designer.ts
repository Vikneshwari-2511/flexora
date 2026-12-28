import { Component, computed, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';

import { themes, sector } from '../../core/services/industries';
import { Storefront } from '../storefront/storefront';
import { Profile, Site, Item } from '../../core/models/models';

@Component({
  selector: 'app-designer',
  imports: [ReactiveFormsModule, Storefront],
  templateUrl: './designer.html',
})
export class Designer {
  profile = input.required<Profile>();
  items = input.required<Item[]>();
  busy = input(false);
  save = output<object>();
  dirty = output<boolean>();
  narrow = signal(false);
  layouts = [
    ['Classic', 'Centred introduction'],
    ['Studio', 'Split photo and story'],
    ['Market', 'Catalogue first'],
  ];
  themes = themes;
  industry = computed(() => sector(this.profile().content.categoryCode));
  applyTheme(index: number) {
    const theme = themes[index];
    this.form.patchValue({ brandColor: theme.color, headingFont: theme.font });
    this.dirty.emit(true);
  }
  fonts = ['Modern', 'Editorial', 'Traditional'];
  form = inject(NonNullableFormBuilder).group({
    template: 'Classic',
    brandColor: '#006958',
    headingFont: 'Modern',
    headline: '',
    tamilHeadline: '',
    tamilDescription: '',
    bannerId: '',
  });
  changes = signal(0);
  photos = computed(() => this.profile().gallery.slice(0, this.profile().galleryLimit));
  site = computed<Site>(() => {
    this.changes();
    const v = this.form.getRawValue(),
      p = this.profile(),
      urls = p.content.galleryUrls.slice(0, p.galleryLimit);
    return {
      ...p.content,
      ...v,
      galleryUrls: urls,
      bannerUrl: urls[this.photos().indexOf(v.bannerId)] ?? null,
    };
  });
  ngOnInit() {
    this.form.valueChanges.subscribe(() => this.changes.update((n) => n + 1));
    this.reset();
  }
  reset() {
    const p = this.profile(),
      s = p.content;
    this.form.reset({
      template: s.template,
      brandColor: s.brandColor,
      headingFont: s.headingFont,
      headline: s.headline ?? '',
      tamilHeadline: s.tamilHeadline ?? '',
      tamilDescription: s.tamilDescription ?? '',
      bannerId: p.bannerId && this.photos().includes(p.bannerId) ? p.bannerId : '',
    });
    this.dirty.emit(false);
  }
  pick(key: 'template' | 'brandColor' | 'bannerId', value: string) {
    this.form.controls[key].setValue(value);
    this.dirty.emit(true);
  }
  submit() {
    const v = this.form.getRawValue();
    this.save.emit({ ...v, bannerId: v.bannerId || null });
  }
}

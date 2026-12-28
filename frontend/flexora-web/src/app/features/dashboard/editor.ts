import { Component, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Profile, days, addressKeys, socialKeys } from '../../core/models/models';
@Component({ selector: 'app-editor', imports: [ReactiveFormsModule], templateUrl: './editor.html' })
export class Editor {
  profile = input.required<Profile>();
  categories = input.required<{ id: string; name: string }[]>();
  busy = input(false);
  save = output<object>();
  invalid = signal('');
  fb = inject(NonNullableFormBuilder);
  days = days;
  links = socialKeys;
  fields = addressKeys;
  labels = {
    addressLine: 'Street address',
    city: 'City',
    state: 'State',
    country: 'Country',
    postalCode: 'Postal code',
    instagram: 'Instagram',
    facebook: 'Facebook',
    youTube: 'YouTube',
    linkedIn: 'LinkedIn',
    website: 'Website',
  };
  form = this.fb.group({
    name: ['', Validators.required],
    categoryId: ['', Validators.required],
    description: '',
    email: ['', Validators.email],
    phone: '',
    whatsAppNumber: '',
    timeZone: ['', Validators.required],
    address: this.fb.group({ addressLine: '', city: '', state: '', country: '', postalCode: '' }),
    socialLinks: this.fb.group({
      instagram: '',
      facebook: '',
      youTube: '',
      linkedIn: '',
      website: '',
    }),
    workingHours: this.fb.array(
      days.map(() => this.fb.group({ mode: 'Unlisted', open: '09:00', close: '17:00' })),
    ),
  });
  ngOnInit() {
    const p = this.profile(),
      s = p.content;
    this.form.patchValue({
      name: s.name,
      categoryId: p.categoryId,
      description: s.description ?? '',
      email: s.email ?? '',
      phone: s.phone ?? '',
      whatsAppNumber: s.whatsAppNumber ?? '',
      timeZone: s.timeZone,
    });
    for (const key of this.fields)
      this.form.controls.address.controls[key].setValue(s.address?.[key] ?? '');
    for (const key of this.links)
      this.form.controls.socialLinks.controls[key].setValue(s.socialLinks?.[key] ?? '');
    for (const h of s.workingHours)
      this.form.controls.workingHours
        .at(h.day)
        .patchValue({
          mode: h.isClosed ? 'Closed' : 'Open',
          open: h.openingTime ?? '09:00',
          close: h.closingTime ?? '17:00',
        });
  }
  submit() {
    const data = this.form.getRawValue();
    this.invalid.set('');
    if (this.form.invalid) {
      this.invalid.set('Check your business name, category, email and time zone.');
      return;
    }
    const hours = data.workingHours.flatMap((v, day) =>
      v.mode === 'Unlisted'
        ? []
        : [
            {
              day,
              isClosed: v.mode === 'Closed',
              openingTime: v.mode === 'Open' ? v.open : null,
              closingTime: v.mode === 'Open' ? v.close : null,
            },
          ],
    );
    if (
      hours.some(
        (h) => !h.isClosed && (!h.openingTime || !h.closingTime || h.openingTime >= h.closingTime),
      )
    ) {
      this.invalid.set('Closing time must be after opening time.');
      return;
    }
    this.save.emit({
      ...data,
      address: Object.values(data.address).some(Boolean) ? data.address : null,
      socialLinks: Object.values(data.socialLinks).some(Boolean) ? data.socialLinks : null,
      workingHours: hours,
    });
  }
}

import { Component, signal, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { sectors } from '../../core/services/industries';
import { Emblem } from '../../shared/illustration';
import { Directory } from './directory';
import { Helper } from '../../shared/helper';
import { Api } from '../../core/api/api';
@Component({ imports: [RouterLink, Directory, Helper, Emblem], templateUrl: './home.html' })
export class Home {
  plans = [
    {
      name: 'Website',
      price: 199,
      options: [],
      copy: 'Owner editing, gallery, catalogue, enquiry form and WhatsApp link.',
    },
    {
      name: 'Payments',
      price: 298,
      options: [2],
      copy: 'Everything in Website plus Razorpay test checkout for priced items.',
    },
    {
      name: 'Dashboard',
      price: 397,
      options: [0, 2],
      copy: 'Everything in Payments plus activity filters, business metrics and payment summaries. Bridal Package C includes booking at ₹546/month.',
    },
  ];
  groups = [
    {
      name: 'Explore',
      links: [
        ['Website designs', 'industries'],
        ['Business directory', 'businesses'],
        ['How it works', 'how'],
      ],
    },
    {
      name: 'For owners',
      links: [
        ['Features', 'features'],
        ['Private designs', 'custom'],
        ['Packages', 'packages'],
        ['Price calculator', 'pricing'],
      ],
    },
    {
      name: 'Flexora',
      links: [
        ['About us', 'about'],
        ['Common questions', 'faq'],
        ['Help centre', 'support'],
      ],
    },
  ];
  sectors = sectors;
  demoGroups = [
    { name: 'Food', codes: ['BAKERY', 'ICE'] },
    { name: 'Bridal & jewellery', codes: ['BRIDAL', 'JEWEL', 'RENTAL'] },
    { name: 'Travel & bikes', codes: ['TRAVEL', 'BIKE'] },
    { name: 'Healthcare', codes: ['DOCTOR', 'THERAPY', 'PHYSIO'] },
    { name: 'Finance', codes: ['FINANCE'] },
    { name: 'Other services', codes: ['OTHER'] },
  ].map((g) => ({ name: g.name, items: sectors.filter((s) => g.codes.includes(s.code)) }));
  api = inject(Api);
  target = computed(() => (this.api.email() ? '/dashboard' : '/register'));
  extras = [
    ['Advanced Admin', 99],
    ['Appointment booking', 149],
    ['Online payments', 99],
  ] as const;
  selected = signal<number[]>([]);
  total = computed(() => 199 + this.selected().reduce((a, i) => a + this.extras[i][1], 0));
  toggle(i: number) {
    this.selected.update((ids) => (ids.includes(i) ? ids.filter((id) => id !== i) : [...ids, i]));
  }
}

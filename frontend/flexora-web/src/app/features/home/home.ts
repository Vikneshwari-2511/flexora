import { Component, signal, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Directory } from './directory';
import { Helper } from '../../shared/helper';
import { Api } from '../../core/api/api';
@Component({ imports: [RouterLink, Directory, Helper], templateUrl: './home.html' })
export class Home {
  slides = [
    { photo: 'p_croissant', title: 'Butter & layers.', question: 'Do you bake fresh every day?' },
    { photo: 'p_strawcake', title: 'Berry sweet.', question: 'Can I order a birthday cake?' },
    { photo: 'g_brownies', title: 'Dark & fudgy.', question: 'Do you make gift boxes?' },
  ];
  index = signal(0);
  active = computed(() => this.slides[this.index()]);
  shift(step: number) {
    this.index.update(i => (i + step + this.slides.length) % this.slides.length);
  }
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

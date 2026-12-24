import { Component, signal, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Directory } from './directory';
import { Helper } from './helper';
import { Api } from './api';
@Component({ imports: [RouterLink, Directory, Helper], templateUrl: './home.html' })
export class Home {
  api = inject(Api);
  target = computed(() => (this.api.email() ? '/dashboard' : '/register'));
  extras = [
    ['Extended gallery', 49],
    ['Appointment booking', 149],
    ['Online payments', 99],
  ] as const;
  selected = signal<number[]>([]);
  total = computed(() => 199 + this.selected().reduce((a, i) => a + this.extras[i][1], 0));
  toggle(i: number) {
    this.selected.update((ids) => (ids.includes(i) ? ids.filter((id) => id !== i) : [...ids, i]));
  }
}

import { Component, input, inject, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Api, problem } from '../../core/api/api';
interface Entry {
  id: string;
  kind: string;
  label: string;
  due: string;
  amount: number;
  status: string;
}
interface Data {
  request: string | null;
  assigned: unknown;
  records: Entry[];
}
@Component({
  selector: 'app-tools',
  imports: [DatePipe],
  template: ` <section class="box operations">
    <h3>Private design</h3>
    <p>
      Share a reference with the platform team. It stays out of the shared design gallery. An
      assigned design changes your published website.
    </p>
    @if (data()?.request) {
      <strong>Review · {{ data()?.request }}</strong>
      @if (data()?.request === 'Assigned' || data()?.assigned) {
        <button class="plain" (click)="save('private/' + !data()?.assigned)">
          {{ data()?.assigned ? 'Use shared design' : 'Use assigned design' }}
        </button>
      }
    }
    <label
      >Design brief<textarea
        #brief
        maxlength="1200"
        placeholder="Which details would you like to keep?"
      ></textarea>
    </label>
    <label>Reference link<input type="url" #link placeholder="https://" /></label>
    <label
      >Or attach HTML or a picture<input
        #file
        type="file"
        accept=".html,.htm,.jpg,.jpeg,.png,.webp"
    /></label>
    <button
      class="btn"
      [disabled]="busy()"
      (click)="submit(brief.value, link.value, file.files?.[0])"
    >
      Send for review
    </button>
    @if (category() === 'FINANCE') {
      <h3>Collection tracker</h3>
      <p>Use a customer reference only. Keep account and identity details out.</p>
      <label>Reference<input #label (input)="error.set('')" maxlength="90" /></label
      ><label>Due date<input #day (input)="error.set('')" type="date" /></label
      ><label
        >Amount (₹)<input #amount (input)="error.set('')" type="number" min="0.01" step="0.01"
      /></label>
      <button
        class="btn"
        [disabled]="busy() || !day.value || !label.value || !amount.value"
        (click)="
          save('collections', {
            label: label.value,
            date: day.value + 'T12:00:00Z',
            amount: +amount.value,
          })
        "
      >
        Add collection
      </button>
      <p>Outstanding ₹{{ sum('Due') }} · Collected ₹{{ sum('Collected') }}</p>
    }
    @if (['DOCTOR', 'THERAPY', 'PHYSIO'].includes(category())) {
      <h3>Appointment calendar</h3>
      @if (booking()) {
        <label
          >New time · {{ zone }}<input #slot (input)="error.set('')" type="datetime-local"
        /></label>
        <button class="btn" [disabled]="busy() || !slot.value" (click)="open(slot.value)">
          Offer appointment
        </button>
      } @else {
        <p>Enable Appointment Booking in Subscription to offer times.</p>
      }
    }
    @if (advanced()) {
      <h3>Business dashboard</h3>
      <div class="stats">
        <article>
          Booked<strong>{{ count('Booked') }}</strong>
        </article>
        <article>
          Completed<strong>{{ count('Completed') }}</strong>
        </article>
        <article>
          Test payments received<strong>₹{{ sum('Paid') }}</strong>
        </article>
        <article>
          Awaiting payment<strong>₹{{ sum('Pending') }}</strong>
        </article>
      </div>
    }
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (message()) {
      <p role="status">{{ message() }}</p>
    }
    <h3>Recent activity</h3>
    <small>Up to 500 records · {{ zone }}</small>
    @for (r of data()?.records; track r.id) {
      <article class="box">
        <strong>{{ r.label }}</strong>
        <p>
          {{ r.kind }} · {{ r.due | date: 'medium' }} · {{ r.status }}
          @if (r.amount) {
            · ₹{{ r.amount }}
          }
        </p>
        @if (r.status === 'Pending') {
          <button class="plain" (click)="save('payments/' + r.id + '/verify')">
            Verify with Razorpay
          </button>
        }
        @for (state of actions(r.status); track state) {
          <button class="plain" [disabled]="busy()" (click)="save('records/' + r.id + '/' + state)">
            Mark {{ state }}
          </button>
        }
      </article>
    } @empty {
      <p>No activity yet.</p>
    }
  </section>`,
})
export class Tools {
  root = input.required<string>();
  category = input.required<string>();
  booking = input(false);
  advanced = input(false);
  changed = output<void>();
  api = inject(Api);
  error = signal('');
  message = signal('');
  busy = signal(false);
  data = signal<Data | null>(null);
  zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  actions(s: string) {
    return s === 'Booked'
      ? ['Completed', 'Cancelled']
      : s === 'Due'
        ? ['Collected']
        : s === 'Open'
          ? ['Cancelled']
          : [];
  }
  count(s: string) {
    return this.data()?.records.filter((x) => x.status === s).length || 0;
  }
  sum(s: string) {
    return (
      (this.data()
        ?.records.filter((x) => x.status === s)
        .reduce((a, x) => a + Math.round(x.amount * 100), 0) || 0) / 100
    );
  }
  ngOnInit() {
    void this.load();
  }
  async load() {
    try {
      this.data.set(await this.api.get<Data>(this.root() + '/profile/tools'));
    } catch (e) {
      this.error.set(problem(e));
    }
  }
  open(value: string) {
    if (value) void this.save('slots', { date: new Date(value).toISOString() });
  }
  async submit(notes: string, link: string, file?: File) {
    if (!notes.trim() || (!link && !file) || (file && file.size > 5242880)) {
      this.error.set('Add a brief and an HTTPS link or a file up to 5 MiB.');
      return;
    }
    let encoded = '';
    if (file) {
      const reader = new FileReader();
      encoded = await new Promise<string>((resolve) => {
        reader.onload = () => resolve(String(reader.result).split(',')[1]);
        reader.onerror = () => resolve('');
        reader.readAsDataURL(file);
      });
    }
    await this.save('reference', {
      notes,
      link,
      file: encoded,
      kind: file?.name
        .split('.')
        .pop()
        ?.toLowerCase()
        .replace(/^jpeg$/, 'jpg')
        .replace(/^htm$/, 'html'),
    });
  }
  async save(path: string, body: unknown = {}) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await this.api.post(this.root() + '/profile/' + path, body);
      await this.load();
      this.message.set('Saved.');
      if (path.startsWith('private/')) this.changed.emit();
    } catch (e) {
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
    }
  }
}

import { Component, computed, input, inject, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Api, problem } from '../../core/api/api';
import { ArtistMonth, localDay } from './artist-month';
interface Booking {
  id: string;
  due: string;
  status: string;
  label: string;
  duration: number;
  buffer: number;
  total: number;
  paid: number;
  link: string | null;
  pending: string | null;
  phone: string | null;
  email: string | null;
}
interface Entry {
  id: string;
  kind: string;
  label: string;
  due: string;
  amount: number;
  status: string;
}
interface Data {
  bookings: Booking[];
  request: string | null;
  assigned: unknown;
  records: Entry[];
}
@Component({
  selector: 'app-tools',
  imports: [DatePipe, ArtistMonth],
  styles: [
    `
      .report {
        background: #113e37;
        color: white;
        padding: clamp(16px, 3vw, 32px);
        border-radius: 22px;
        margin-bottom: 24px;
      }
      .report h3,
      .report strong,
      .report small {
        color: inherit;
      }
      .metrics,
      .filters {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(min(100%, 145px), 1fr));
        gap: 12px;
        margin: 16px 0;
      }
      .metrics article {
        padding: 16px;
        background: #ffffff12;
        border-radius: 16px;
        overflow-wrap: anywhere;
      }
      .metrics strong {
        display: block;
        font-size: 1.55rem;
        color: #dbf6ce;
      }
      @media (prefers-reduced-motion: no-preference) {
        .metrics article {
          animation: showMetric 0.4s ease-out backwards;
        }
        .metrics article:nth-child(even) {
          animation-delay: 0.1s;
        }
        @keyframes showMetric {
          from {
            opacity: 0;
            transform: translateY(9px);
          }
        }
      }
    `,
  ],
  template: ` <section class="box operations">
    @if (advanced() && data()) {
      <section class="report">
        <h3>{{ title() }} · Dashboard</h3>
        <div class="metrics">
          @if (category() === 'FINANCE') {
            <article>
              Outstanding<strong>₹{{ sum('Due') }}</strong>
            </article>
            <article>
              Collected<strong>₹{{ sum('Collected') }}</strong>
            </article>
          } @else if (['BRIDAL', 'DOCTOR', 'THERAPY', 'PHYSIO'].includes(category())) {
            <article>
              Booked<strong>{{ count('Booked') }}</strong>
            </article>
            <article>
              Completed<strong>{{ count('Completed') }}</strong>
            </article>
          } @else {
            <article>
              Inbox enquiries<strong>{{ enquiries() }}</strong>
            </article>
            <article>
              Catalogue items<strong>{{ items() }}</strong>
            </article>
          }
          <article>
            Receipts including manual<strong>₹{{ sum('Paid') }}</strong>
          </article>
          <article>
            @if (category() === 'BRIDAL') {
              Balance due<strong>₹{{ outstanding() }}</strong>
            } @else {
              Pending payments<strong>₹{{ sum('Pending') }}</strong>
            }
          </article>
        </div>
        <small>Payments, collections and appointments cover the latest 500 records by date.</small>
        <a href="#activity" (click)="$event.preventDefault(); activity.scrollIntoView()"
          >Review activity ↓</a
        >
      </section>
    }
    <details class="design-request" [open]="category() !== 'BRIDAL'"><summary>Private design</summary><div>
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
    </button></div></details>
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
    @if (['BRIDAL', 'DOCTOR', 'THERAPY', 'PHYSIO'].includes(category())) {
      <h3>{{ category() === 'BRIDAL' ? 'Bridal booking calendar' : 'Appointment calendar' }}</h3>
      @if (category() === 'BRIDAL') {
        <p>
          Offer a start time for each event. Leave time for travel and preparation. Review the venue
          and ready-by time before confirming. Contact the bride directly with your decision.
        </p>
        <h4>Awaiting confirmation · {{ count('Requested') }}</h4>
        <div class="artist-planner"><artist-month [events]="data()?.bookings || []" (filter)="day.set($event)" /><div class="timing"><h4>Session timing</h4>
        <label
          >Makeup duration (minutes)<input
            type="number"
            min="15"
            max="720"
            [value]="duration"
            (input)="duration = +$any($event.target).value"
        /></label>
        <label
          >Travel & setup after appointment (minutes)<input
            type="number"
            min="0"
            max="360"
            [value]="buffer"
            (input)="buffer = +$any($event.target).value"
        /></label>
        </div></div><h4>{{ day() || 'All dates' }} · {{ schedule().length }} {{ schedule().length === 1 ? 'appointment' : 'appointments' }}</h4>
        @for (r of schedule(); track r.id) {
          <article class="box appointment-card">
            <strong>{{ r.due | date: 'medium' }} · {{ r.status }}</strong>
            <p>{{ r.label }}</p>
            <p>
              {{ r.duration }} min + {{ r.buffer }} min travel · Free after
              {{ end(r) | date: 'medium' }}
            </p>
            @for (state of actions(r.status); track state) {
              <button
                class="plain"
                [disabled]="busy()"
                (click)="save('records/' + r.id + '/' + state)"
              >
                {{
                  state === 'Booked'
                    ? 'Confirm booking'
                    : state === 'Cancelled'
                      ? 'Cancel'
                      : 'Complete'
                }}
              </button>
            }
            @if (r.status !== 'Open') {
              <p>
                Package ₹{{ r.total }} · Received ₹{{ r.paid }} ·
                {{ r.status === 'Cancelled' ? 'Review refund' : 'Balance' }} ₹{{
                  r.status === 'Cancelled' ? r.paid : balance(r)
                }}
              </p>
              @if (r.pending) {
                <small role="status">{{ syncNotice() || "Waiting for payment · checks automatically" }}</small>
                <a [href]="r.link" target="_blank" rel="noopener">Test link ↗</a>
                <button class="plain" (click)="save('payments/' + r.pending + '/verify')">
                  Check now
                </button>
              } @else if (
                payment() && ['Booked', 'Completed'].includes(r.status) && balance(r) > 0
              ) {
                <label
                  >Advance or balance (₹)<input
                    #amt
                    type="number"
                    min="1"
                    step="0.01"
                    [max]="balance(r)"
                    [value]="balance(r)"
                /></label>
                <button class="plain" [disabled]="busy()" (click)="collect(r, +amt.value, false)">
                  Record manual receipt
                </button>
                <button class="plain" [disabled]="busy()" (click)="collect(r, +amt.value, true)">
                  Create test payment link
                </button>
              }
              <details>
                <summary>Customer update · review before sending</summary>
                <p>{{ note(r) }}</p>
                @if (wa(r)) {
                  <a [href]="wa(r)" target="_blank" rel="noopener noreferrer"
                    >Open WhatsApp draft ↗</a
                  >
                }
                @if (r.email) {
                  <a [href]="mail(r)">Open email draft ↗</a>
                }
              </details>
            }
          </article>
        } @empty {
          <p>No appointments for this date.</p>
        }
      }
      @if (booking() || category() === 'BRIDAL') {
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
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (message()) {
      <p role="status">{{ message() }}</p>
    }
    <h3 #activity id="activity">Recent activity</h3>
    @if (advanced()) {
      <div class="filters">
        <label
          >Search activity<input
            type="search"
            [value]="term()"
            (input)="term.set($any($event.target).value)"
        /></label>
        <label
          >Status<select [value]="status()" (change)="status.set($any($event.target).value)">
            <option value="">All statuses</option>
            @for (state of statuses(); track state) {
              <option [value]="state">{{ state }}</option>
            }
          </select></label
        >
        <button class="plain" (click)="term.set(''); status.set('')">Clear filters</button>
      </div>
      <p aria-live="polite">{{ visible().length }} matching records</p>
    }
    <small>Up to 500 records · {{ zone }}</small>
    @for (r of visible(); track r.id) {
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
      <p>{{ data()?.records?.length ? 'No matching activity.' : 'No activity yet.' }}</p>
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
  title = input('');
  items = input(0);
  enquiries = input(0);
  term = signal('');
  status = signal('');
  payment = input(false);
  duration = 120;
  buffer = 30;
  day = signal('');
  schedule = computed(() =>
    (this.data()?.bookings ?? []).filter(
      (r) => !this.day() || localDay(new Date(r.due)) === this.day(),
    ),
  );
  end(r: Booking) {
    return new Date(Date.parse(r.due) + (r.duration + r.buffer) * 60000);
  }
  outstanding = computed(() => (this.data()?.bookings ?? [])
    .filter(r => r.status === 'Booked' || r.status === 'Completed')
    .reduce((paise, r) => paise + Math.max(0, Math.round(this.balance(r) * 100)), 0) / 100);
  balance(r: Booking) {
    return Math.round((r.total - r.paid) * 100) / 100;
  }
  collect(r: Booking, amount: number, online: boolean) {
    if (amount < 1 || amount > this.balance(r))
      return this.error.set('Check the amount against the remaining balance.');
    if (!online && !confirm('Record ₹' + amount + ' already received for this booking?')) return;
    void this.save('bridal/' + r.id + '/receipts', { amount, expectedPaid: r.paid, online });
  }
  note(r: Booking) {
    return (
      this.title() +
      ' · Bridal appointment ' +
      new Date(r.due).toLocaleString('en-IN', { timeZoneName: 'short' }) +
      ' · ' +
      (r.status === 'Booked' ? 'Confirmed' : r.status) +
      (r.status === 'Cancelled'
        ? ''
        : (r.total ? ' · Balance ₹' + this.balance(r) : '') +
          (r.link ? ' · Test payment only ' + r.link : ''))
    );
  }
  wa(r: Booking) {
    const n = r.phone?.replace(/\D/g, '') || '';
    return n.length >= 10
      ? 'https://wa.me/' +
          (n.length === 10 ? '91' : '') +
          n +
          '?text=' +
          encodeURIComponent(this.note(r))
      : '';
  }
  mail(r: Booking) {
    return (
      'mailto:' +
      encodeURIComponent(r.email || '') +
      '?subject=Bridal%20appointment&body=' +
      encodeURIComponent(this.note(r))
    );
  }
  statuses = computed(() => Array.from(new Set(this.data()?.records.map((r) => r.status))).sort());
  visible = computed(() =>
    (this.data()?.records ?? []).filter(
      (r) =>
        !this.advanced() ||
        ((!this.status() || r.status === this.status()) &&
          [r.kind, r.label, r.status]
            .join(' ')
            .toLowerCase()
            .includes(this.term().trim().toLowerCase())),
    ),
  );
  zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  actions(s: string) {
    if (s === 'Requested') return ['Booked', 'Cancelled'];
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
  syncNotice = signal('');
  private timer?: ReturnType<typeof setInterval>;
  private syncing = false;
  private cursor = 0;
  private refreshVisible = () => { if (!document.hidden) void this.syncPayment(); };
  ngOnInit() {
    void this.load();
    this.timer = setInterval(this.refreshVisible, 12000);
    document.addEventListener('visibilitychange', this.refreshVisible);
  }
  ngOnDestroy() {
    clearInterval(this.timer);
    document.removeEventListener('visibilitychange', this.refreshVisible);
  }
  private async syncPayment() {
    const current = this.data();
    if (!current || this.busy() || this.syncing || this.category() !== 'BRIDAL') return;
    const pending = current.bookings.flatMap(b => b.pending ? [b.pending] : []);
    if (!pending.length) return;
    const path = this.root() + '/profile';
    const id = pending[this.cursor++ % pending.length];
    this.syncing = true;
    try {
      const result = await this.api.post<{pending: boolean} | null>(path + '/payments/' + id + '/verify?background=true');
      this.syncNotice.set('');
      if (result?.pending) return;
      const updated = await this.api.get<Data>(path + '/tools');
      if (this.data() === current && !this.busy() && this.root() + '/profile' === path) {
        this.data.set(updated);
        this.message.set('Payment verified automatically.');
      }
    } catch {
      this.syncNotice.set('Automatic check delayed · retrying');
    } finally {
      this.syncing = false;
    }
  }
  async load() {
    try {
      this.status.set('');
      this.data.set(await this.api.get<Data>(this.root() + '/profile/tools'));
    } catch (e) {
      this.error.set(problem(e));
    }
  }
  open(value: string) {
    if (value)
      void this.save('slots', {
        date: new Date(value).toISOString(),
        duration: this.duration,
        buffer: this.buffer,
      });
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

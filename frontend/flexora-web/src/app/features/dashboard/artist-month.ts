import { Component, computed, input, signal, output } from '@angular/core';
export interface DayEvent {
  due: string;
  status: string;
}
export function localDay(d: Date) {
  return [
    d.getFullYear(),
    String(d.getMonth() + 1).padStart(2, '0'),
    String(d.getDate()).padStart(2, '0'),
  ].join('-');
}
@Component({
  selector: 'artist-month',
  template: ` <div class="month">
    <div>
      <button aria-label="Previous month" (click)="move(-1)">‹</button
      ><strong>{{ caption() }}</strong
      ><button aria-label="Next month" (click)="move(1)">›</button>
    </div>
    <section>
      @for (day of weekdays; track day) {
        <small>{{ day }}</small>
      }
      @for (day of cells(); track $index) {
        @if (day) {
          <button
            [class.occupied]="day.count>0" [class.today]="day.key === today"
            [attr.aria-pressed]="day.key === picked()"
            [attr.aria-label]="day.key + ' · ' + day.count + ' slots'"
            (click)="pick(day.key)"
          >
            {{ day.n }}
            @if (day.count) {
              <b>{{ day.count }}</b>
            }
          </button>
        } @else {
          <span></span>
        }
      }
    </section>
    <div>
      <small>Appointments & slots · local time</small
      ><button (click)="pick('')">All dates</button>
    </div>
  </div>`,
  styles: [
    `
      .month {
        padding: 14px;
        border-radius: 20px;
        background: #fff8f4;
        color: #522436;
        margin-block: 16px;
        max-width: 620px;
      }
      .month div {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 6px;
      }
      .month section {
        display: grid;
        grid-template-columns: repeat(7, minmax(0, 1fr));
        gap: 3px;
        margin: 12px 0;
        text-align: center;
      }
      .month button.occupied{background:#f5dcce;color:#702844;font-weight:700}
      .month button.occupied[aria-pressed=true]{background:#702844;color:white}
      .month button {
        padding: 7px 1px;
        min-width: 0;
        border: 0;
        border-radius: 8px;
        position: relative;
        background: white;
        color: #582337;
        font-size: 14px;
        min-height: 40px;
      }
      .month div button {
        padding: 6px 10px;
        min-width: 36px;
      }
      .month small {
        font-size: 11px;
        color: inherit;
      }
      .month button.today {
        outline: 1px solid #963958;
      }
      .month button[aria-pressed='true'],
      .month button:hover {
        background: #702844;
        color: white;
      }
      .month b {
        display: block;
        font-size: 10px;
        background: #f4d7ba;
        color: #60213a;
        border-radius: 20px;
      }
    `,
  ],
})
export class ArtistMonth {
  events = input.required<DayEvent[]>();
  filter = output<string>();
  picked = signal('');
  today = localDay(new Date());
  month = signal(new Date());
  ngOnInit(){
    const first=this.events().find(e=>new Date(e.due)>=new Date() && e.status!=='Cancelled');
    if(first)this.month.set(new Date(first.due));
  }
  weekdays = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa'];
  caption = computed(() =>
    this.month().toLocaleDateString('en-IN', { month: 'long', year: 'numeric' }),
  );
  cells = computed(() => {
    const y = this.month().getFullYear(),
      m = this.month().getMonth(),
      first = new Date(y, m, 1).getDay();
    const counts = new Map<string, number>();
    for (const e of this.events()) {
      if (e.status==='Cancelled') continue;
      const key = localDay(new Date(e.due));
      counts.set(key, (counts.get(key) || 0) + 1);
    }
    return Array.from({ length: first + new Date(y, m + 1, 0).getDate() }, (_, i) => {
      if (i < first) return null;
      const n = i - first + 1,
        key = localDay(new Date(y, m, n));
      return { n, key, count: counts.get(key) || 0 };
    });
  });
  pick(key: string) {
    this.picked.set(key);
    this.filter.emit(key);
  }
  move(n: number) {
    this.month.update((d) => new Date(d.getFullYear(), d.getMonth() + n, 1));
    this.pick('');
  }
}

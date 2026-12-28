import { Component, inject, signal } from '@angular/core';
import { Api, problem } from '../../core/api/api';

interface Review {
  id: string;
  revision: string;
  name: string;
  brief: string;
  link?: string;
  kind?: string;
  state: string;
}
interface Shop {
  id: string;
  name: string;
  slug: string;
  status: string;
}
interface Summary {
  users: number;
  total: number;
  plans: number;
  monthly: number;
  usage: { name: string; count: number }[];
  businesses: Shop[];
}

@Component({
  selector: 'app-platform',
  template: ` <section class="wrap" aria-labelledby="title">
    <small>AGAM / PLATFORM ADMIN</small>
    <div class="row">
      <h1 id="title">Platform overview</h1>
      <button [disabled]="busy()" (click)="load(page())">Refresh</button>
    </div>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
    @if (busy()) {
      <p role="status">Updating overview…</p>
    }
    @if (data(); as d) {
      <div class="stats">
        <article>
          Businesses<strong>{{ d.total }}</strong>
        </article>
        <article>
          Registered users<strong>{{ d.users }}</strong>
        </article>
        <article>
          Active plans<strong>{{ d.plans }}</strong>
        </article>
        <article>
          Estimated monthly revenue<strong>₹{{ d.monthly.toLocaleString('en-IN') }}</strong>
        </article>
      </div>
      <p>Demo billing · Estimate includes active monthly INR plans for active businesses only.</p>
      <h2>Feature subscriptions</h2>
      <div class="stats">
        @for (item of d.usage; track item.name) {
          <article>
            {{ item.name }} <b>{{ item.count }}</b>
          </article>
        } @empty {
          <p>No active features yet.</p>
        }
      </div>
      <h2>Private designs</h2>
      <button class="plain" (click)="review()">Review requests</button>
      @for (r of requests(); track r.id) {
        <article class="box">
          <b>{{ r.name }} · {{ r.state }}</b>
          <p>{{ r.brief }}</p>
          <p>{{ r.link }}</p>
          @if (r.kind) {
            <button class="plain" (click)="attachment(r)">
              Download {{ r.kind }} as untrusted data
            </button>
          }
          @if (r.state === 'Pending') {
            <label
              >Private layout<select #layout>
                <option>Arch</option>
                <option>Spread</option>
                <option>Reject</option>
              </select></label
            >
            <label>Accent<input type="color" #colour value="#734132" /></label>
            <button class="btn" (click)="decide(r, layout.value, colour.value)">
              Apply decision
            </button>
          }
        </article>
      }
      <h2>Businesses</h2>
      @for (shop of d.businesses; track shop.id) {
        <div class="row shop">
          <div>
            <b>{{ shop.name }}</b
            ><br />/{{ shop.slug }}
          </div>
          <span class="state" [class.active]="shop.status === 'Active'">{{ shop.status }}</span>
          @if (shop.status === 'Active' || shop.status === 'Suspended') {
            <button class="danger" [disabled]="busy()" (click)="deactivate(shop)">
              Deactivate
            </button>
          }
          @if (['Active', 'Suspended', 'Deactivated'].includes(shop.status)) {
            <button
              [disabled]="busy()"
              (click)="change(shop)"
              [class.danger]="shop.status === 'Active'"
            >
              {{ shop.status === 'Active' ? 'Suspend' : 'Reactivate' }}
            </button>
          }
        </div>
      } @empty {
        <p>No businesses on this page.</p>
      }
      <div class="row">
        <button [disabled]="busy() || page() === 1" (click)="load(page() - 1)">Previous</button>
        Page {{ page() }}
        <button [disabled]="busy() || page() * 20 >= d.total" (click)="load(page() + 1)">
          Next
        </button>
      </div>
    }
  </section>`,
  styles: [
    `
      section {
        padding-block: 3rem;
        overflow-wrap: anywhere;
      }
      small {
        letter-spacing: 0.14em;
        color: #146655;
      }
      h1 {
        font-size: clamp(1.8rem, 4vw, 3rem);
        margin: 0;
      }
      h2 {
        margin: 2rem 0 1rem;
        font-size: clamp(22px, 3vw, 30px);
        letter-spacing: -0.035em;
      }
      .stats + p {
        margin-top: 12px;
        font-size: 14px;
        color: #39564f;
      }
      .row,
      article {
        display: flex;
        align-items: center;
        gap: 1rem;
        justify-content: space-between;
        flex-wrap: wrap;
        padding: 1rem 0;
      }
      .stats {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(min(100%, 220px), 1fr));
        gap: 12px;
      }
      article {
        background: #eef6f2;
        padding: 1.25rem;
        border-radius: 16px;
        color: #184a40;
      }
      strong {
        font-size: 1.8rem;
        width: 100%;
      }
      .state {
        border-radius: 20px;
        background: #ffe9d8;
        color: #893820;
        padding: 5px 12px;
        font-weight: 650;
        font-size: 14px;
      }
      .state.active {
        background: #e2f1df;
        color: #124e34;
      }
      .shop {
        border-bottom: 1px solid #dce5df;
        margin: 0;
      }
      .shop div {
        overflow-wrap: anywhere;
        min-width: 0;
      }
      .stats article {
        font-variant-numeric: tabular-nums;
      }
      @media (max-width: 600px) {
        .shop {
          display: grid;
          grid-template-columns: minmax(0, 1fr) auto;
          gap: 10px;
        }
        .shop button {
          min-height: 44px;
          padding-inline: 8px;
        }
        .stats {
          grid-template-columns: repeat(2, minmax(0, 1fr));
          gap: 8px;
        }
        article {
          font-size: 14px;
          padding: 12px;
        }
        strong {
          font-size: 1.35rem;
        }
      }
      .shop div {
        flex: 1 1 12rem;
      }
      button {
        background: white;
        border: 1px solid #bdd2ca;
        border-radius: 10px;
        padding: 0.65rem 1rem;
        color: #145744;
        cursor: pointer;
      }
      button:disabled {
        opacity: 0.5;
        cursor: default;
      }
      .danger,
      [role='alert'] {
        color: #a3312a;
      }
    `,
  ],
})
export class Platform {
  requests = signal<Review[]>([]);
  async review() {
    try {
      this.requests.set(await this.api.get<Review[]>('platform/references'));
    } catch (e) {
      this.error.set(problem(e));
    }
  }
  async attachment(r: Review) {
    try {
      const data = await this.api.download('platform/references/' + r.id + '/' + r.revision);
      const a = document.createElement('a');
      a.href = URL.createObjectURL(data);
      a.download = 'reference-' + r.revision + (r.kind === 'html' ? '.html.txt' : '.bin');
      a.click();
      setTimeout(() => URL.revokeObjectURL(a.href), 1000);
    } catch (e) {
      this.error.set(problem(e));
    }
  }
  async decide(r: Review, layout: string, colour: string) {
    if (!confirm('Apply ' + layout + ' to ' + r.name + ' only?')) return;
    try {
      await this.api.post('platform/references/' + r.id + '/' + r.revision, { layout, colour });
      await this.review();
    } catch (e) {
      this.error.set(problem(e));
    }
  }
  private api = inject(Api);
  data = signal<Summary | null>(null);
  error = signal('');
  busy = signal(false);
  page = signal(1);

  constructor() {
    void this.load(1);
  }

  async load(page: number, action?: string) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      if (action) await this.api.post(action);
      this.data.set(await this.api.get<Summary>('platform?page=' + page));
      this.page.set(page);
    } catch (e) {
      this.data.set(null);
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
    }
  }

  deactivate(shop: Shop) {
    if (
      confirm(
        'Deactivate ' +
          shop.name +
          ' (/' +
          shop.slug +
          ')? Owner access and the public site will stop. Data and plan records will be kept.',
      )
    ) {
      void this.load(this.page(), 'platform/' + shop.id + '/deactivate');
    }
  }

  change(shop: Shop) {
    const suspend = shop.status === 'Active';
    const effect = suspend
      ? 'Disable owner access and hide the public site'
      : 'Restore access and any published site';
    if (confirm(effect + ' for ' + shop.name + ' (/' + shop.slug + ')?')) {
      void this.load(this.page(), 'platform/' + shop.id + (suspend ? '/suspend' : '/activate'));
    }
  }
}

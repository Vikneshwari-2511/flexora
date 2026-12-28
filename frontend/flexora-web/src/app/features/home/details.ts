import { Component, inject, signal } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { KeyValuePipe } from '@angular/common';
import { Api } from '../../core/api/api';
import { Site, Item } from '../../core/models/models';
@Component({
  imports: [RouterLink, KeyValuePipe],
  template: ` <section class="wrap tour">
    <a routerLink="/" fragment="businesses">← Business directory</a>
    @if (result(); as r) {
      @let s = r.site;
      <div class="tour-head" [style.border-top-color]="s.brandColor">
        @if (s.logoUrl) {
          <img [src]="s.logoUrl" alt="" width="72" />
        }
        <small>{{ s.category }}</small>
        <h1>{{ s.name }}</h1>
        <p>{{ s.headline }}</p>
        <p>{{ s.description }}</p>
        <div class="tour-links">
          <a class="btn" [routerLink]="['/site', s.slug]">Visit website ↗</a>
          @if (s.whatsAppUrl) {
            <a [href]="s.whatsAppUrl" rel="noopener" target="_blank">WhatsApp ↗</a>
          }
          @if (s.categoryCode) {
            <a [routerLink]="['/demo', s.categoryCode]">Try a sample website & dashboard →</a>
          }
        </div>
      </div>
      @if (s.bannerUrl) {
        <img class="tour-banner" [src]="s.bannerUrl" alt="Business banner" />
      }
      <div class="tour-list">
        <article>
          <h3>Contact</h3>
          @if (s.phone) {
            <a [href]="'tel:' + s.phone">{{ s.phone }}</a>
          }
          @if (s.email) {
            <a [href]="'mailto:' + s.email">{{ s.email }}</a>
          }
          @for (a of s.address | keyvalue; track a.key) {
            @if (a.value) {
              <span>{{ a.value }} </span>
            }
          }
          @for (link of s.socialLinks | keyvalue; track link.key) {
            @if (link.value?.startsWith('https://')) {
              <a [href]="link.value" target="_blank" rel="noopener">{{ link.key }} ↗</a>
            }
          }
          @if (!s.email && !s.phone && !s.address) {
            <p>Visit the website to send an enquiry.</p>
          }
        </article>
        <article>
          <h3>Opening hours</h3>
          <small>{{ s.timeZone }}</small>
          @for (h of s.workingHours; track h.day) {
            <p>
              {{ days[h.day] }} ·
              {{
                h.isClosed
                  ? 'Closed'
                  : h.openingTime?.slice(0, 5) + ' – ' + h.closingTime?.slice(0, 5)
              }}
            </p>
          } @empty {
            <p>Contact the business for timings.</p>
          }
        </article>
      </div>
      @if (r.items.length) {
        <h2>Catalogue</h2>
        <div class="tour-list">
          @for (i of r.items; track i.id) {
            <article>
              @if (i.imageUrl) {
                <img [src]="i.imageUrl" [alt]="i.name" />
              }
              <h3>{{ i.name }}</h3>
              <p>{{ i.description }}</p>
              @if (i.price !== null) {
                <strong>₹{{ i.price }}</strong>
              }
              @if (!i.isAvailable) {
                · Unavailable
              }
            </article>
          }
        </div>
      }
      @if (s.galleryUrls.length) {
        <h2>Gallery</h2>
        <div class="tour-list">
          @for (photo of s.galleryUrls; track $index) {
            <img loading="lazy" [src]="photo" [alt]="s.name + ' gallery ' + ($index + 1)" />
          }
        </div>
      }
    } @else {
      <p role="status">{{ status() }}</p>
    }
  </section>`,
})
export class Details {
  days = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  result = signal<{ site: Site; items: Item[] } | null>(null);
  status = signal('Loading business…');
  constructor() {
    const slug = inject(ActivatedRoute).snapshot.paramMap.get('slug')!;
    inject(Api)
      .get<{ site: Site; items: Item[] }>(
        'public/' + encodeURIComponent(slug) + '?includeCatalogue=true',
      )
      .then((r) => this.result.set(r))
      .catch(() =>
        this.status.set('Business unavailable. Return to the directory to try another listing.'),
      );
  }
}

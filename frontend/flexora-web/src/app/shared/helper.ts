import {Api} from '../core/api/api';
import { inject, Component, input, signal, computed, ElementRef, viewChild } from '@angular/core';
import { Site, Item, days } from '../core/models/models';
import { sector } from '../core/services/industries';

@Component({
  selector: 'app-helper',
  template: ` <aside class="helper" (keydown.escape)="close()">
    @if (open()) {
      <section aria-label="Chat assistant">
        <div class="bot-head">
          <strong>{{ site()?.name || 'Flexora' }} · Help</strong>
          <button aria-label="Close chat" (click)="close()">×</button>
        </div>
        <div class="transcript" role="log" aria-live="polite" #log>
          <p>Hi! I’m a local assistant for business questions. Please keep personal details out of chat.</p>
          @for (pair of history(); track $index) {
            <p class="question">{{ pair.q }}</p>
            <p>{{ pair.a }}</p>
          }
        </div>
        <div class="quick">
          @for (q of suggestions(); track q) {
            <button (click)="reply(q)">{{ q }}</button>
          }
        </div>
        <form (submit)="$event.preventDefault(); reply(box.value); box.value = ''">
          <input
            aria-label="Chat question"
            maxlength="160"
            placeholder="Ask a question"
            #box
            autocomplete="off"
          />
          <button aria-label="Send chat question">Send</button>
        </form>
      </section>
    } @else {
      <button
        class="chat-launch"
        aria-label="Open chat"
        #launch
        (click)="open.set(true); focusBox()"
      >
        <svg
          viewBox="0 0 24 24"
          width="22"
          fill="none"
          stroke="currentColor"
          stroke-width="1.8"
          aria-hidden="true"
        >
          <path d="M5 17H3V4h18v13H11l-6 4zM7 9h10M7 13h6" />
        </svg>
        Help
      </button>
    }
  </aside>`,
})
export class Helper {
  site = input<Site>();
  items = input<Item[]>([]);
  open = signal(false);
  history = signal<{ q: string; a: string }[]>([]);
  suggestions = computed(() =>
    this.site()
      ? ['Prices', 'Hours', 'Contact', 'How to enquire']
      : ['Pricing', 'Find a shop', 'Cancel', 'Export'],
  );
  box = viewChild<ElementRef<HTMLInputElement>>('box');
  log = viewChild<ElementRef<HTMLElement>>('log');
  launch = viewChild<ElementRef<HTMLButtonElement>>('launch');
  focusBox() {
    setTimeout(() => this.box()?.nativeElement.focus());
  }
  close() {
    this.open.set(false);
    setTimeout(() => this.launch()?.nativeElement.focus());
  }
  api=inject(Api);
  async reply(raw: string) {
    const q = raw.trim();
    if (!q) return;
    let a=this.answer(q.toLowerCase());
    if(a.startsWith('Try an item')||a.startsWith('I can explain')){
     try{const {intent}=await this.api.post<{intent:string|null}>('assistant',{question:q,shop:!!this.site()});
     if(intent)a=this.answer(intent)}catch{/* use local menu when inference is unavailable */}
    }
    this.history.update(h=>[...h.slice(-7),{q,a}]);
    setTimeout(() => {
      const log = this.log()?.nativeElement;
      if (log) log.scrollTop = log.scrollHeight;
    });
  }
  answer(q: string) {
    const s = this.site();
    if (!s) {
      if (/pric|cost|plan|how much|விலை/.test(q))
        return 'Basic website is ₹199/month. Payment integration adds ₹99 for a ₹298 total. Demo billing takes no payment.';
      if (/export|download|data/.test(q))
        return 'Open Dashboard → Export data to download profile JSON, catalogue CSV or enquiries CSV.';
      if (/cancel|stop/.test(q))
        return 'Open Subscription and choose Cancel subscription. Public access stops, but your data stays available for export.';
      if (/find|shop|business|directory/.test(q))
        return 'Under Businesses, pick a category or search a name. Visit website opens a published store.';
      if (/start|publish|register/.test(q))
        return 'Register, create your business, confirm a demo plan and open Website to publish.';
      return 'I can explain pricing, finding a business, publishing, cancellation and exports.';
    }
    if (/hours|open|time|நேரம்/.test(q))
      return s.workingHours.length
        ? s.timeZone +
            '\n' +
            s.workingHours
              .map(
                (h) =>
                  days[h.day] +
                  ' ' +
                  (h.isClosed ? 'Closed' : h.openingTime + ' – ' + h.closingTime),
              )
              .join('\n')
        : 'No hours listed. Ask the owner through the enquiry form.';
    if (/contact|phone|where|address|location|தொடர்பு/.test(q))
      return (
        [s.phone, s.email, s.address?.addressLine, s.address?.city].filter(Boolean).join('\n') ||
        'Use the enquiry form below the catalogue.'
      );
    if (/enquir|rent|book\b|booking|order|quote|callback/.test(q))
      return (
        'Choose “' +
        sector(s.categoryCode).action +
        '” and send your details in the enquiry form. The owner must confirm availability.'
      );
    const matches = this.items().filter((i) => q.includes(i.name.toLowerCase()));
    if (matches.length || /pric|cost|menu|service|விலை/.test(q))
      return (
        (matches.length ? matches : this.items())
          .slice(0, 8)
          .map(
            (i) =>
              i.name +
              ' · ' +
              (!i.isAvailable
                ? 'Currently unavailable'
                : i.price == null
                  ? 'Ask for price'
                  : '₹' + i.price),
          )
          .join('\n') || 'No prices listed. Ask the owner for a quote.'
      );
    return 'Try an item name, prices, hours, contact or how to enquire.';
  }
}

import { serviceGroup } from '../../core/services/bridal-services';
import { Component, inject, input, signal, computed } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormGroupDirective, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Helper } from '../../shared/helper';
import { Emblem } from '../../shared/illustration';
import { sector, themes } from '../../core/services/industries';
import { Api, problem } from '../../core/api/api';
import { Site, Item, days, socialKeys } from '../../core/models/models';

@Component({
  selector: 'app-storefront',
  imports: [ReactiveFormsModule, Emblem, Helper],
  templateUrl: './storefront.html',
})
export class Storefront {
  ticket = signal('');
  progress = signal('');
  private timer?: ReturnType<typeof setInterval>;
  private checking=false;
  private key(){return 'bridal-status:'+this.site().slug}
  ngOnInit(){
    if(this.preview()||this.site().categoryCode!=='BRIDAL')return;
    try{this.ticket.set(sessionStorage.getItem(this.key())||'')}catch{}
    void this.refreshBooking();
    this.timer=setInterval(()=>{if(!document.hidden && !['Cancelled','Completed'].includes(this.progress()))void this.refreshBooking()},30000);
  }
  ngOnDestroy(){clearInterval(this.timer)}
  async refreshBooking(){
    const ticket=this.ticket();
    if(!ticket||this.checking)return;
    this.checking=true;
    try{
      const result=await this.api.post<{status:string}>('public/bridal-status',{ticket});
      if(ticket===this.ticket())this.progress.set(result.status);
    }catch{if(ticket===this.ticket())this.progress.set('Unable to refresh. Check with the artist.')}
    finally{this.checking=false}
  }
  site = input.required<Site>();
  items = input.required<Item[]>();
  preview = input(false);
  payment=input(false);
  payable = computed(() => this.items().filter(i => i.isAvailable && i.price && i.price >= 1));
  slots=input<{id:string;due:string}[]>([]);
  slot=signal(''); booked=signal(''); payError=signal(''); paying=signal(false);
  async pay(id:string){
    if(!id||this.paying())return;
    this.paying.set(true);this.payError.set('');
    try{const result=await this.api.post<{url:string}>('public/'+this.site().slug+'/pay/'+id);
      location.assign(result.url)
    }catch(e){this.payError.set(problem(e))}finally{this.paying.set(false)}
  }
  bridalBooking(root:HTMLElement){
    const demo=document.getElementById('demo-booking');
    if(this.preview() && demo)demo.scrollIntoView();
    else this.browseBakery(root,'.contact-grid');
  }
  chooseSlot(id:string){
    this.slot.set(id);
    const selected=this.slots().find(t=>t.id===id);
    this.details.set(!!selected && this.industry().code==='BRIDAL');
    this.form.controls.date.setValue(selected?new Intl.DateTimeFormat('sv-SE',{timeZone:this.site().timeZone}).format(new Date(selected.due)):'');
  }
  datetime(date:string){return new Date(date).toLocaleString()}
  api = inject(Api);
  tamil = signal(false);
  industry = computed(() => sector(this.site().categoryCode));
  mood = computed(() => themes.findIndex((t) => t.color === this.site().brandColor.toLowerCase()));
  maavu = computed(() => !this.site().assignment && this.industry().code === 'BAKERY' && this.site().template === 'Classic');
  browseBakery(el: HTMLElement, selector: string) {
    el.querySelector(selector)?.scrollIntoView({
      block: 'start',
      behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth',
    });
  }
  sweet = computed(() => !this.site().assignment && this.industry().code === 'BAKERY' && this.site().template === 'Studio');
  counter = computed(() => !this.site().assignment && this.industry().code === 'BAKERY' && this.site().template === 'Market');
  chosen = signal<string | null>(null);
  pick = computed<Item | undefined>(
    () =>
      this.items().find((i) => i.id === this.chosen()) ??
      this.items().find((i) => i.isAvailable) ??
      this.items()[0],
  );
  stepPick(delta: number) {
    const list = this.items();
    if (list.length)
      this.chosen.set(list[(list.indexOf(this.pick()!) + delta + list.length) % list.length].id);
  }
  featured = computed(() => this.items().find((i) => i.isAvailable && i.imageUrl));
  query = signal('');
  categoryFilter = signal('');
  serviceCategories = computed(() => [...new Set(this.items().map(i => serviceGroup(i.name)))]);
  menu = computed(() => {
    const group = this.categoryFilter();
    if (this.industry().code === 'BRIDAL' && group && this.serviceCategories().includes(group))
      return this.items().filter(i => serviceGroup(i.name) === group);
    const term = this.query().trim().toLowerCase();
    return this.sweet() && term
      ? this.items().filter((i) =>
          [i.name, i.description].some((t) => t?.toLowerCase().includes(term)),
        )
      : this.items();
  });
  searchBakes(root: HTMLElement, term: string) {
    this.query.set(term);
    this.browseBakery(root, '.products');
  }
  details = signal(false);
  start() {
    if (this.preview()) return;
    this.details.set(true);
    this.sent.set(false);
    setTimeout(() => document.getElementById('request-date')?.focus());
  }
  days = days;
  tamilDays = ['ஞாயிறு', 'திங்கள்', 'செவ்வாய்', 'புதன்', 'வியாழன்', 'வெள்ளி', 'சனி'];
  light = computed(() => {
    const hex = (this.site().assignment?.colour || this.site().brandColor).slice(1);
    const rgb = [0, 2, 4]
      .map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
      .map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
    return rgb[0] * 0.2126 + rgb[1] * 0.7152 + rgb[2] * 0.0722 > 0.179;
  });
  links = socialKeys;
  address = computed(() => {
    const a = this.site().address;
    return a
      ? [a.addressLine, a.city, a.state, a.postalCode, a.country].filter(Boolean).join(', ')
      : '';
  });
  busy = signal(false);
  error = signal('');
  sent = signal(false);
  form = inject(NonNullableFormBuilder).group({
    name: ['', Validators.required],
    phone: '',
    email: ['', Validators.email],
    itemId: '',
    message: '',
    website: '',
    date: '',
    detail: '',
    extra: '',
  });
  ask(item: Item) {
    if (this.preview()) return;
    this.form.controls.itemId.setValue(item.id);
    this.sent.set(false);
    document.getElementById('visitor-name')?.focus();
  }
  async send(directive: FormGroupDirective) {
    if (this.preview() || this.busy()) return;
    this.error.set('');
    this.sent.set(false);
    const { date, detail, extra, ...data } = this.form.getRawValue();
    if (this.slot() && !data.message.trim()) data.message = 'Appointment request';
    if (this.details()) {
      const kind = this.industry();
      if (
        date &&
        date <
          new Intl.DateTimeFormat('sv-SE', { timeZone: this.site().timeZone }).format(new Date())
      ) {
        this.error.set('Please choose today or a future date.');
        return;
      }
      if (!date || !String(detail ?? '').trim() || !String(extra ?? '').trim()) {
        this.error.set('Complete the three request fields or choose General enquiry.');
        return;
      }
      if (kind.code === 'RENTAL' && detail < date) {
        this.error.set('Return date must be on or after the rental start.');
        return;
      }
      if (
        (kind.code === 'BAKERY' && (!Number.isInteger(+detail) || +detail < 1)) ||
        (kind.code === 'TRAVEL' && (!Number.isInteger(+extra) || +extra < 1))
      ) {
        this.error.set('Enter a positive whole number.');
        return;
      }
      const values = [date, String(detail), String(extra)];
      data.message = [
        kind.task,
        ...kind.fields.map((label, i) => label + ' · ' + values[i].trim()),
        data.message.trim(),
      ]
        .filter(Boolean)
        .join('\n');
      if (data.message.length > 2000) {
        this.error.set('Shorten your message to fit the request details.');
        return;
      }
    }
    if (
      this.form.invalid ||
      !data.name.trim() ||
      !data.message.trim() ||
      !(data.email.trim() || data.phone.trim())
    ) {
      this.error.set('Enter your name, message and a valid email or phone number.');
      return;
    }
    this.busy.set(true);
    try {
      const result=await this.api.post<{ticket:string}|null>('public/' + this.site().slug + '/enquiries', {
        ...data,
        itemId: data.itemId || null,
        slotId:this.slot()||null,venue:this.slot()?detail:null,ceremony:this.slot()?extra:null,
        message:this.slot()?'Appointment '+this.slots().find(x=>x.id===this.slot())?.due+' · '+data.message:data.message,
      });
      if(result?.ticket){this.ticket.set(result.ticket);this.progress.set('Requested');try{sessionStorage.setItem(this.key(),result.ticket)}catch{}}
      this.booked.set(this.slot());this.slot.set('');directive.resetForm();
      this.details.set(false);
      this.sent.set(true);
    } catch (e) {
      this.error.set(problem(e));
    } finally {
      this.busy.set(false);
    }
  }
}
@Component({
  imports: [Storefront],
  template: ` <section class="wrap public-page">
    @if (site(); as s) {
      <app-storefront [site]="s" [items]="items()" [payment]="payment()" [slots]="slots()"/>
    } @else if (error()) {
      <h2>Website unavailable</h2>
      <p role="alert">{{ error() }}</p>
    } @else {
      <p role="status">Opening website…</p>
    }
  </section>`,
})
export class PublicSite {
payment=signal(false);slots=signal<{id:string;due:string}[]>([]);
  api = inject(Api);
  site = signal<Site | null>(null);
  items = signal<Item[]>([]);
  error = signal('');
  constructor() {
    const slug = encodeURIComponent(inject(ActivatedRoute).snapshot.paramMap.get('slug')!);
    const url = 'public/' + slug;
    this.api
      .get<{ site: Site; items: Item[]; payment:boolean;slots:{id:string;due:string}[] }>(url + '?includeCatalogue=true')
      .then(({ site: s, items,payment,slots }) => {this.payment.set(payment);this.slots.set(slots||[]);
        this.items.set(items);
        this.site.set(s);
      })
      .catch((e) =>
        this.error.set(
          e.status === 404 ? 'This business has not published a website here.' : problem(e),
        ),
      );
  }
}

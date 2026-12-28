import { Component, input } from '@angular/core';
@Component({
  selector: 'app-emblem',
  styles: [':host{display:inline-flex;max-width:100%}:host(.category-icon){max-width:64px} svg{width:100%;height:auto;display:block}'],
  template: ` <svg
    viewBox="0 0 160 128"
    fill="none"
    stroke="currentColor"
    stroke-width="3"
    stroke-linecap="round"
    stroke-linejoin="round"
    aria-hidden="true"
  >
    <circle cx="80" cy="64" r="56" fill="currentColor" opacity=".08" stroke="none" />
    <path d="M22 24v12m-6-6h12m104 49v16m-8-8h16M113 16l5 5-5 5-5-5z" stroke-width="2" />
    @switch (code()) {
      @case ('ICE'){<path d="M54 59h52l-26 54zM55 59a26 26 0 1 1 50 0M67 60l22 32M92 61L71 92"/>}
@case ('DOCTOR'){<path d="M68 21h24v29h29v24H92v29H68V74H39V50h29z"/>}
@case ('THERAPY'){<path d="M80 101Q14 56 50 31q18-11 30 8 12-19 30-8 36 25-30 70z"/>}
@case ('PHYSIO'){<circle cx="80" cy="25" r="10"/><path d="M36 37l44 16 44-16M80 53v22l-29 32m29-32 29 32"/>}
@case ('JEWEL'){<path d="M35 49l21-24h48l21 24-45 55zM35 49h90M80 104L63 49l17-24 17 24z"/>}
@case ('BAKERY') {
        <path
          d="M38 66q0-15 15-15h54q15 0 15 15v34H38zM38 68q8 14 17 0t17 0t17 0t17 0t16 0M38 88h84M29 101h102M80 50V36M77 34q-8-6 3-17 10 14 2 17zM54 50q-6-13 8-13t8 13m20 0q-6-13 8-13t8 13"
        />
      }
      @case ('BRIDAL') {
        <path
          d="M80 108Q36 84 47 36q25 6 33 30 8-24 33-30 11 48-33 72zM65 44Q70 28 80 18q10 10 15 26M45 65L24 54q3 47 56 54 53-7 56-54l-21 11M80 108V66"
        />
      }
      @case ('RENTAL') {
        <path d="M28 24q52 109 104 0M37 24q43 83 86 0M80 79q-36 36 0 36 36 0 0-36zM80 92v12" />
        @for (x of [0, 1, 2, 3, 4, 5, 6]; track x) {
          <circle cx="80" cy="65" r="4" [attr.transform]="'rotate(' + (x - 3) * 17 + ' 80 13)'" />
        }
      }
      @case ('TRAVEL') {
        <circle cx="100" cy="37" r="13" />
        <path
          d="M21 87l42-55 41 55m-23-28 20-7 35 35M48 52l13 6 10-8 12 9M23 88h112M70 88q52 7 8 14-27 4-12 10M22 42h17"
        />
      }
      @case ('BIKE') {
        <circle cx="43" cy="84" r="21" />
        <circle cx="117" cy="84" r="21" />
        <path d="M43 84l23-36h35L78 84H43m35 0L58 34H46m71 50L96 30h16q15 0 6 12M43 34h26" />
      }
      @case ('FINANCE') {
        <path
          d="M34 100h93M44 90V71h13v19m16 0V57h13v33m16 0V43h13v47M40 56l27-20 12 7 34-22m-18 0h18v13"
        />
      }
      @default {
        <path
          d="M35 54l9-26h72l9 26q-7 21-22 6-11 15-23 0-12 15-23 0-15 15-22-6zM43 67v35h74V67m-49 35V77h24v25"
        />
      }
    }
  </svg>`,
})
export class Emblem {
  code = input.required<string>();
}

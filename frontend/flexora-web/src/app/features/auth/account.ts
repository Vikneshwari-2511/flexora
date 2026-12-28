import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, problem } from '../../core/api/api';
@Component({
  imports: [ReactiveFormsModule, RouterLink],
  template: ` <section class="wrap split account">
    <div>
      <div class="eyebrow"><i></i> Flexora by AGAM</div>
      <h2>
        {{ admin ? 'Platform' : join ? 'A new start' : 'Welcome' }} <em>{{ admin ? 'administration' : join ? 'for your shop.' : 'back.' }}</em>
      </h2>
      <img src="shop.svg" alt="" />
    </div>
    <form class="panel" [attr.aria-busy]="busy()" [formGroup]="form" (ngSubmit)="submit()">
      <h3>{{ admin ? 'Super admin login' : join ? 'Create your account' : 'Log in to Flexora' }}</h3>
      @if (join) {
        <label
          >First name<input formControlName="firstName" maxlength="100" autocomplete="given-name"
        /></label>
      }
      <label
        >Email<input formControlName="email" type="email" autocomplete="email" maxlength="254"
      /></label>
      <label
        >Password<input
          formControlName="password"
          [type]="reveal() ? 'text' : 'password'"
          [attr.aria-invalid]="form.controls.password.touched && form.controls.password.invalid"
          aria-describedby="password-help"
          [autocomplete]="join ? 'new-password' : 'current-password'"
          maxlength="256"
      /></label>
      @if (join) {
        <small id="password-help">Use 12+ characters with uppercase, lowercase, a number and a symbol.</small>
      } @else {
        <small id="password-help">Use the password you registered with.</small>
      }
      <button class="reveal" type="button" (click)="reveal.set(!reveal())">
        {{ reveal() ? "Hide password" : "Show password" }}
      </button>
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
      <button class="btn" [disabled]="busy()">
        {{ busy() ? 'Please wait…' : join ? 'Create account' : 'Log in' }} →
      </button>
      @if(admin){<a routerLink="/login">Business owner login</a>}@else{<a class="textlink" [routerLink]="join ? '/login' : '/register'">{{
        join ? 'Already registered? Log in' : 'New here? Create an account'
      }}</a>}
    </form>
  </section>`,
})
export class Account {
  router = inject(Router);
  api = inject(Api);
  admin=this.router.url.startsWith('/admin/');
  join = this.router.url.startsWith('/register');
  busy = signal(false);
  reveal = signal(false);
  error = signal('');
  form = new FormGroup({
    firstName: new FormControl('', {
      nonNullable: true,
      validators: this.join ? [Validators.pattern(/.*\S.*/), Validators.required] : [],
    }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        ...(this.join
          ? [
              Validators.minLength(12),
              Validators.pattern(/^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^a-zA-Z0-9]).+$/),
            ]
          : []),
      ],
    }),
  });
  async submit() {
    if (this.busy()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      const { firstName, email } = this.form.controls;
      this.error.set(firstName.invalid ? "Enter your first name." : email.invalid
        ? "Enter a valid email address." : this.join
        ? "Check the password requirements above." : "Enter your password.");
      return;
    }
    this.busy.set(true);
    this.error.set('');
    const data = this.form.getRawValue();
    let created = false;
    try {
      if (this.join) {
        await this.api.post('auth/register', data);
        created = true;
      }
      await this.api.post(this.admin?'auth/admin-login':'auth/login', { email: data.email, password: data.password });
      if (!(await this.api.session())) {
        this.error.set('Session unavailable. Use HTTPS and allow cookies.');
        return;
      }
      await this.router.navigateByUrl(this.admin?'/platform':'/dashboard');
    } catch (e) {
      this.error.set(created ? 'Account created. Please log in.' : problem(e));
    } finally {
      this.busy.set(false);
    }
  }
}

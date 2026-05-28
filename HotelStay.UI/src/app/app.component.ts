import { Component } from '@angular/core';

@Component({
  selector: 'app-root',
  template: `
    <mat-toolbar color="primary" class="top-toolbar">
      <div class="brand-block">
        <span class="brand-title">HotelStay - SkyRoute</span>
        <span class="brand-subtitle">Passenger-friendly hotel booking</span>
      </div>
      <span class="spacer"></span>
      <button mat-button class="nav-button" routerLink="/">
        <mat-icon>search</mat-icon>
        <span>Search</span>
      </button>
      <button mat-button class="nav-button" routerLink="/book">
        <mat-icon>event</mat-icon>
        <span>Book</span>
      </button>
      <button mat-button class="nav-button" routerLink="/status">
        <mat-icon>confirmation_number</mat-icon>
        <span>Status</span>
      </button>
    </mat-toolbar>
    <div class="container">
      <router-outlet></router-outlet>
    </div>
  `,
  styles: [
    `.container { padding: 16px; max-width: 1200px; margin: 0 auto; }
     .spacer { flex: 1 1 auto; }
     .top-toolbar { gap: 8px; align-items: center; }
     .brand-block { display:flex; flex-direction:column; line-height:1.1; }
     .brand-title { font-size: 1.05rem; font-weight: 700; }
     .brand-subtitle { font-size: 0.65rem; opacity: 0.78; margin-top: 4px; }
     .nav-button { display:flex; align-items:center; gap: 8px; border-radius:999px; }`
  ]
})
export class AppComponent { }

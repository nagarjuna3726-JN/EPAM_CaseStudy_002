import { Component, OnInit } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { HotelService } from '../shared/hotel.service';
import { ActivatedRoute } from '@angular/router';
import { firstValueFrom } from 'rxjs';

@Component({
  selector: 'app-booking',
  templateUrl: './booking.component.html'
})
export class BookingComponent implements OnInit {
  form: ReturnType<FormBuilder['group']>;

  destinations = ['New York', 'London', 'Paris', 'Dubai', 'Tokyo'];
  confirmation: any = null;

  constructor(private fb: FormBuilder, private hotel: HotelService, private route: ActivatedRoute) {
    this.form = this.fb.group({
      passengerName: ['', Validators.required],
      documentType: ['NationalId', Validators.required],
      documentNumber: ['', Validators.required],
      destination: ['', Validators.required],
      checkIn: [null, Validators.required],
      checkOut: [null, Validators.required],
      roomType: ['Standard']
    });
  }

  ngOnInit(): void {
    const provider = this.route.snapshot.queryParamMap.get('provider');
    if (provider) {
      // optional pre-fill logic
    }
  }

  private getErrorMessage(err: any): string {
    if (typeof err?.error === 'string') {
      return err.error;
    }

    if (err?.error && typeof err.error === 'object') {
      if (typeof err.error.message === 'string') {
        return err.error.message;
      }
      if (typeof err.error.title === 'string') {
        return err.error.title;
      }
      try {
        return JSON.stringify(err.error);
      } catch {
        return 'Booking failed. Please try again.';
      }
    }

    if (typeof err?.message === 'string') {
      return err.message;
    }

    return 'Booking failed. Please try again.';
  }

  async submit() {
    if (this.form.invalid) return;
    const payload = this.form.value;
    try {
      const res: any = await firstValueFrom(this.hotel.book(payload));
      this.confirmation = res;
    } catch (err: any) {
      this.confirmation = { error: this.getErrorMessage(err) };
    }
  }
}

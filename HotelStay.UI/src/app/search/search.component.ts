import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup } from '@angular/forms';
import { HotelService, HotelRoom } from '../shared/hotel.service';
import { firstValueFrom } from 'rxjs';

@Component({
  selector: 'app-search',
  templateUrl: './search.component.html',
  styleUrls: ['./search.component.css']
})
export class SearchComponent implements OnInit {
  form: FormGroup;
  results: HotelRoom[] = [];
  loading = false;

  destinations = ['New York', 'London', 'Paris', 'Dubai', 'Tokyo'];
  roomTypes = ['Standard','Deluxe','Suite'];
  hotelImages = [
    'assets/hotel-default.svg',
    'assets/hotel-city.svg',
    'assets/hotel-luxury.svg'
  ];

  constructor(private fb: FormBuilder, private hotel: HotelService) {
    this.form = this.fb.group({
      destination: [''],
      checkIn: [null],
      checkOut: [null],
      roomType: ['']
    });
  }

  ngOnInit(): void { }

  getHotelImage(index: number): string {
    return this.hotelImages[index % this.hotelImages.length];
  }

  getStarSymbols(rating: number | undefined): string {
    const safeRating = Math.max(0, Math.min(5, rating ?? 0));
    return '★'.repeat(safeRating);
  }

  async search() {
    if (!this.form.value.destination || !this.form.value.checkIn || !this.form.value.checkOut) return;
    this.loading = true;
    try {
      const resp = await firstValueFrom(this.hotel.search(
        this.form.value.destination,
        this.form.value.checkIn,
        this.form.value.checkOut,
        this.form.value.roomType || null
      ));
      this.results = resp || [];
    } finally {
      this.loading = false;
    }
  }
}

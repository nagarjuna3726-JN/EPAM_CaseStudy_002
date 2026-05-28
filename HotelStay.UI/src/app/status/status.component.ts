import { Component } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { HotelService } from '../shared/hotel.service';
import { firstValueFrom } from 'rxjs';

@Component({
  selector: 'app-status',
  templateUrl: './status.component.html'
})
export class StatusComponent {
  form: ReturnType<FormBuilder['group']>;
  status: any = null;

  constructor(private fb: FormBuilder, private hotel: HotelService) {
    this.form = this.fb.group({ reference: [''] });
  }

  async check() {
    const ref = this.form.value.reference;
    if (!ref) return;
    this.status = await firstValueFrom(this.hotel.status(ref));
  }
}

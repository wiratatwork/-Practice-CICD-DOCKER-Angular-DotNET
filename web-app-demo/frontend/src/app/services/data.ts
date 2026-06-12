import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ApiValuesResponse {
  message: string;
  data: string[];
}

@Injectable({
  providedIn: 'root'
})
export class DataService {
  private apiUrl = 'https://localhost:7245/api/values';

  constructor(private http: HttpClient) { }

  getValues(): Observable<ApiValuesResponse> {
    return this.http.get<ApiValuesResponse>(this.apiUrl);
  }
}

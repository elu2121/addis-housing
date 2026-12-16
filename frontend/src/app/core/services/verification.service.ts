import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { VerificationStatusResponse } from '../models/verification-admin.models';

@Injectable({ providedIn: 'root' })
export class VerificationService {
  private readonly http = inject(HttpClient);
  private readonly base = API_CONFIG.baseUrl;

  getMyStatus(): Observable<VerificationStatusResponse> {
    return this.http.get<VerificationStatusResponse>(`${this.base}/api/verification/me`);
  }

  submit(documentType: string, frontPhoto: File, backPhoto?: File | null): Observable<VerificationStatusResponse> {
    const formData = new FormData();
    formData.append('DocumentType', documentType);
    formData.append('frontPhoto', frontPhoto);
    if (backPhoto) {
      formData.append('backPhoto', backPhoto);
    }
    return this.http.post<VerificationStatusResponse>(`${this.base}/api/verification`, formData);
  }

  getDocumentPhotoBlob(submissionId: string, side: 'front' | 'back' = 'front'): Observable<Blob> {
    return this.http.get(`${this.base}/api/verification/${submissionId}/photos/${side}`, {
      responseType: 'blob'
    });
  }
}

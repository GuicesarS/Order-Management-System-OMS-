import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../auth/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  function requestWithToken(token: string | null) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { getToken: () => token } }
      ]
    });
    TestBed.inject(HttpClient).get('/api/Order').subscribe();
    return TestBed.inject(HttpTestingController).expectOne('/api/Order').request;
  }

  it('sends the JWT in the Authorization header', () => {
    expect(requestWithToken('abc').headers.get('Authorization')).toBe('Bearer abc');
  });

  it('sends no Authorization header without a token', () => {
    expect(requestWithToken(null).headers.has('Authorization')).toBe(false);
  });
});

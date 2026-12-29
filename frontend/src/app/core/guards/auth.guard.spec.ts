import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
  const navigate = vi.fn();

  function runGuard(authenticated: boolean) {
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { isAuthenticated: () => authenticated } },
        { provide: Router, useValue: { navigate } }
      ]
    });
    return TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot)
    );
  }

  beforeEach(() => navigate.mockClear());

  it('lets an authenticated user through', () => {
    expect(runGuard(true)).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('blocks an anonymous user and redirects to the login page', () => {
    expect(runGuard(false)).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});

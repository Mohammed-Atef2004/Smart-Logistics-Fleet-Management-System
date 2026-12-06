import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import * as QRCode from 'qrcode';
import { Setup2FAResponse, UserProfile } from '../../core/models/api.models';
import { ProfileService } from '../../core/services/api/profile.service';
import { ToastService } from '../../core/services/toast.service';
import { parseApiError } from '../../core/utils/error-parser';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [FormsModule, DatePipe, StatusBadgeComponent],
  template: `
    <div class="page-header">
      <div>
        <h1>Profile &amp; Account Security</h1>
        <p>Manage your identity details, password, phone number, and TOTP Two-Factor Authentication.</p>
      </div>
    </div>

    @if (errorMsg()) {
      <div class="alert alert-danger">{{ errorMsg() }}</div>
    }

    @if (profile(); as p) {
      <div class="card" style="margin-bottom: 20px;">
        <div class="card-header">
          <h2>Account Overview</h2>
          <app-status-badge [status]="p.isActive ? 'Active' : 'Inactive'" />
        </div>
        <div class="card-body detail-grid">
          <div class="kv-item"><span class="kv-label">User ID</span><span class="kv-value mono">{{ p.id }}</span></div>
          <div class="kv-item"><span class="kv-label">Username</span><span class="kv-value mono">{{ p.username }}</span></div>
          <div class="kv-item"><span class="kv-label">Full Name</span><span class="kv-value">{{ p.firstname }} {{ p.lastname }}</span></div>
          <div class="kv-item"><span class="kv-label">Email</span><span class="kv-value">{{ p.email }}</span></div>
          <div class="kv-item"><span class="kv-label">Phone Number</span><span class="kv-value mono">{{ p.phoneNumber || 'Not set' }}</span></div>
          <div class="kv-item"><span class="kv-label">Role</span><span class="kv-value">{{ p.role }}</span></div>
          <div class="kv-item"><span class="kv-label">Email Confirmed</span><span class="kv-value">{{ p.isEmailConfirmed ? 'Yes' : 'No' }}</span></div>
          <div class="kv-item"><span class="kv-label">Last Login</span><span class="kv-value">{{ p.lastLogin ? (p.lastLogin | date: 'medium') : '—' }}</span></div>
        </div>
      </div>
    }

    <div class="panels-grid">
      <div class="card">
        <div class="card-header"><h3>Update Name</h3></div>
        <form class="card-body form-grid" (ngSubmit)="changeName()">
          <div class="form-field"><label>First Name</label><input name="fn" required [(ngModel)]="nameForm.firstName" /></div>
          <div class="form-field"><label>Last Name</label><input name="ln" required [(ngModel)]="nameForm.lastName" /></div>
          <div class="form-field full"><button type="submit" class="btn btn-primary">Update Name</button></div>
        </form>
      </div>

      <div class="card">
        <div class="card-header"><h3>Set Phone Number</h3></div>
        <form class="card-body form-grid" (ngSubmit)="setPhone()">
          <div class="form-field full"><label>Phone Number</label><input name="ph" required [(ngModel)]="phoneForm.newPhoneNumber" placeholder="+201001234567" /></div>
          <div class="form-field"><label>Current Password</label><input name="phPwd" type="password" required [(ngModel)]="phoneForm.currentPassword" /></div>
          <div class="form-field"><label>2FA Code (if enabled)</label><input name="ph2fa" [(ngModel)]="phoneForm.twoFactorCode" /></div>
          <div class="form-field full"><button type="submit" class="btn btn-primary">Save Phone Number</button></div>
        </form>
      </div>

      <div class="card">
        <div class="card-header"><h3>Change Email</h3></div>
        <form class="card-body form-grid" (ngSubmit)="changeEmail()">
          <div class="form-field full"><label>New Email Address</label><input name="em" type="email" required [(ngModel)]="emailForm.newEmail" /></div>
          <div class="form-field"><label>Current Password</label><input name="emPwd" type="password" required [(ngModel)]="emailForm.currentPassword" /></div>
          <div class="form-field"><label>2FA Code (if enabled)</label><input name="em2fa" [(ngModel)]="emailForm.twoFactorCode" /></div>
          <div class="form-field full"><button type="submit" class="btn btn-primary">Request Email Change</button></div>
        </form>
      </div>

      <div class="card">
        <div class="card-header"><h3>Change Password</h3></div>
        <form class="card-body form-grid" (ngSubmit)="changePassword()">
          <div class="form-field full"><label>Current Password</label><input name="curPwd" type="password" required [(ngModel)]="passForm.currentPassword" /></div>
          <div class="form-field"><label>New Password</label><input name="newPwd" type="password" required [(ngModel)]="passForm.newPassword" /></div>
          <div class="form-field"><label>2FA Code (if enabled)</label><input name="p2fa" [(ngModel)]="passForm.twoFactorCode" /></div>
          <div class="form-field full"><button type="submit" class="btn btn-primary">Update Password</button></div>
        </form>
      </div>
    </div>

    <div class="card" style="margin-top: 20px;">
      <div class="card-header">
        <h2>Two-Factor Authentication (TOTP)</h2>
        <button type="button" class="btn btn-sm btn-primary" (click)="begin2FASetup()">Generate 2FA QR Code</button>
      </div>
      <div class="card-body twofa-grid">
        <div>
          @if (twoFactorSetup(); as setup) {
            <div class="qr-box">
              @if (qrDataUrl()) {
                <img [src]="qrDataUrl()" alt="2FA QR Code" width="180" height="180" />
              }
              <div style="margin-top:10px">
                <span class="kv-label">Manual Secret Key</span>
                <div class="mono" style="font-size:13px;word-break:break-all;margin-top:4px">{{ setup.secret }}</div>
              </div>
            </div>

            <form (ngSubmit)="confirm2FA()" style="margin-top:14px;display:flex;gap:10px;align-items:flex-end;flex-wrap:wrap">
              <div class="form-field" style="flex:1;min-width:160px">
                <label>6-Digit TOTP Code</label>
                <input name="totpConfirm" maxlength="6" required [(ngModel)]="confirmCode" class="mono" placeholder="123456" />
              </div>
              <button type="submit" class="btn btn-success">Confirm &amp; Enable 2FA</button>
            </form>
          } @else {
            <p style="color:var(--text-secondary);margin-top:0">
              Click <strong>Generate 2FA QR Code</strong> to link an authenticator app (Google Authenticator, Authy, 1Password).
            </p>
          }
        </div>

        <div class="disable-box">
          <h4 style="margin:0 0 10px">Disable 2FA</h4>
          <form class="form-grid" (ngSubmit)="disable2FA()">
            <div class="form-field full">
              <label>Current Password</label>
              <input name="disPwd" type="password" required [(ngModel)]="disableForm.password" />
            </div>
            <div class="form-field full">
              <label>Current 6-Digit TOTP Code</label>
              <input name="disCode" maxlength="6" required [(ngModel)]="disableForm.totpCode" class="mono" />
            </div>
            <div class="form-field full">
              <button type="submit" class="btn btn-danger">Disable 2FA</button>
            </div>
          </form>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .panels-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 20px;

      @media (max-width: 900px) {
        grid-template-columns: 1fr;
      }
    }
    .twofa-grid {
      display: grid;
      grid-template-columns: 1.2fr 1fr;
      gap: 24px;

      @media (max-width: 900px) {
        grid-template-columns: 1fr;
      }
    }
    .qr-box {
      padding: 16px;
      border: 1px solid var(--border-color);
      border-radius: 12px;
      background: var(--bg-subtle);
      display: inline-block;
    }
    .disable-box {
      padding: 16px;
      border: 1px solid var(--danger-ring);
      background: var(--danger-soft);
      border-radius: 12px;
    }
  `]
})
export class ProfileComponent implements OnInit {
  private readonly api = inject(ProfileService);
  private readonly toast = inject(ToastService);

  readonly profile = signal<UserProfile | null>(null);
  readonly errorMsg = signal('');
  readonly twoFactorSetup = signal<Setup2FAResponse | null>(null);
  readonly qrDataUrl = signal('');

  nameForm = { firstName: '', lastName: '' };
  phoneForm = { newPhoneNumber: '', currentPassword: '', twoFactorCode: '' };
  emailForm = { newEmail: '', currentPassword: '', twoFactorCode: '' };
  passForm = { currentPassword: '', newPassword: '', twoFactorCode: '' };
  confirmCode = '';
  disableForm = { password: '', totpCode: '' };

  ngOnInit(): void {
    this.loadProfile();
  }

  loadProfile(): void {
    this.errorMsg.set('');
    this.api.getProfile().subscribe({
      next: (p) => {
        this.profile.set(p);
        this.nameForm = { firstName: p.firstname, lastName: p.lastname };
      },
      error: (err) => this.errorMsg.set(parseApiError(err))
    });
  }

  changeName(): void {
    this.api.changeName(this.nameForm.firstName, this.nameForm.lastName).subscribe({
      next: () => {
        this.toast.success('Name updated');
        this.loadProfile();
      },
      error: (err) => this.toast.error('Failed', parseApiError(err))
    });
  }

  setPhone(): void {
    this.api
      .setPhoneNumber(
        this.phoneForm.newPhoneNumber,
        this.phoneForm.currentPassword,
        this.phoneForm.twoFactorCode
      )
      .subscribe({
        next: () => {
          this.toast.success('Phone number updated');
          this.phoneForm.currentPassword = '';
          this.loadProfile();
        },
        error: (err) => this.toast.error('Failed', parseApiError(err))
      });
  }

  changeEmail(): void {
    this.api
      .changeEmail(
        this.emailForm.newEmail,
        this.emailForm.currentPassword,
        this.emailForm.twoFactorCode
      )
      .subscribe({
        next: (msg) => {
          this.toast.success('Confirmation sent', msg);
          this.emailForm.currentPassword = '';
        },
        error: (err) => this.toast.error('Failed', parseApiError(err))
      });
  }

  changePassword(): void {
    this.api
      .changePassword(
        this.passForm.currentPassword,
        this.passForm.newPassword,
        this.passForm.twoFactorCode
      )
      .subscribe({
        next: () => {
          this.toast.success('Password updated');
          this.passForm = { currentPassword: '', newPassword: '', twoFactorCode: '' };
        },
        error: (err) => this.toast.error('Failed', parseApiError(err))
      });
  }

  begin2FASetup(): void {
    this.api.setup2FA().subscribe({
      next: async (res) => {
        if (!res.isSuccess || !res.value) {
          this.toast.error('2FA setup failed', res.error?.message);
          return;
        }
        this.twoFactorSetup.set(res.value);
        try {
          const url = await QRCode.toDataURL(res.value.qrCodeUri, { width: 180, margin: 1 });
          this.qrDataUrl.set(url);
        } catch {
          this.qrDataUrl.set('');
        }
      },
      error: (err) => this.toast.error('2FA setup failed', parseApiError(err))
    });
  }

  confirm2FA(): void {
    const setup = this.twoFactorSetup();
    if (!setup) return;
    this.api.confirm2FASetup(this.confirmCode.trim(), setup.secret).subscribe({
      next: (msg) => {
        this.toast.success('2FA Enabled', msg);
        this.twoFactorSetup.set(null);
        this.confirmCode = '';
      },
      error: (err) => this.toast.error('Invalid 2FA code', parseApiError(err))
    });
  }

  disable2FA(): void {
    this.api.disable2FA(this.disableForm.password, this.disableForm.totpCode.trim()).subscribe({
      next: () => {
        this.toast.info('2FA Disabled');
        this.disableForm = { password: '', totpCode: '' };
      },
      error: (err) => this.toast.error('Failed to disable 2FA', parseApiError(err))
    });
  }
}

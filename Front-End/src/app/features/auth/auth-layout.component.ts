import { Component } from '@angular/core';

@Component({
  selector: 'app-auth-layout',
  standalone: true,
  template: `
    <div class="auth-page">
      <div class="auth-hero">
        <div class="hero-inner">
          <div class="hero-badge">SLFMS v1.0 · .NET 10 + Angular</div>
          <h1>Smart Logistics &amp; Fleet Control Tower</h1>
          <p>
            End-to-end fleet lifecycle, dispatch operations, route tracking, warehouse inventory,
            billing, and insurance claims — unified in one command center.
          </p>
          <div class="hero-metrics">
            <div class="metric">
              <strong>10</strong>
              <span>Domain Aggregates</span>
            </div>
            <div class="metric">
              <strong>TOTP</strong>
              <span>2FA Protected</span>
            </div>
            <div class="metric">
              <strong>RBAC</strong>
              <span>Role-Based Access</span>
            </div>
          </div>
        </div>
      </div>
      <div class="auth-panel">
        <div class="auth-card">
          <ng-content />
        </div>
      </div>
    </div>
  `,
  styles: [`
    .auth-page {
      min-height: 100vh;
      display: grid;
      grid-template-columns: 1.05fr 1fr;
      background: var(--bg-canvas);
    }

    .auth-hero {
      background: radial-gradient(circle at top right, #1e3a8a 0%, #0f172a 60%);
      color: #f8fafc;
      padding: 48px;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    .hero-inner {
      max-width: 460px;
    }

    .hero-badge {
      display: inline-block;
      padding: 5px 12px;
      border-radius: 999px;
      background: rgba(59, 130, 246, 0.2);
      border: 1px solid rgba(96, 165, 250, 0.35);
      color: #93c5fd;
      font-size: 12px;
      font-weight: 600;
      margin-bottom: 18px;
    }

    .auth-hero h1 {
      margin: 0 0 14px;
      font-size: 32px;
      line-height: 1.2;
      font-weight: 700;
      letter-spacing: -0.02em;
    }

    .auth-hero p {
      margin: 0 0 28px;
      color: #cbd5e1;
      font-size: 15px;
      line-height: 1.6;
    }

    .hero-metrics {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 12px;
    }

    .metric {
      padding: 14px;
      border-radius: 10px;
      background: rgba(255, 255, 255, 0.06);
      border: 1px solid rgba(255, 255, 255, 0.08);
      strong {
        display: block;
        font-size: 18px;
        color: #ffffff;
      }
      span {
        font-size: 12px;
        color: #94a3b8;
      }
    }

    .auth-panel {
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 32px 24px;
    }

    .auth-card {
      width: 100%;
      max-width: 430px;
      background: var(--bg-surface);
      border: 1px solid var(--border-color);
      border-radius: 16px;
      padding: 32px;
      box-shadow: var(--shadow-md);
    }

    @media (max-width: 900px) {
      .auth-page { grid-template-columns: 1fr; }
      .auth-hero { display: none; }
    }
  `]
})
export class AuthLayoutComponent {}

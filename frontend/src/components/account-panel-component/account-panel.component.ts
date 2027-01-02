import { Component, computed, DestroyRef, inject, signal, Signal, WritableSignal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { Account, AccountDetail, accountDetails, formatDuration, HosterLimit, hosterName, planLabel, planTone, Usage } from '../../data/account';
import { Tone } from '../../data/download';
import { formatBytes } from '../../data/format';
import { AccountService } from '../../services/account.service';
import { errorMessage } from '../../services/http-error';
import { NotificationService } from '../../services/notification.service';
import { ConfirmActionDialogComponent } from '../confirm-action-dialog-component/confirm-action-dialog.component';
import { ProgressBarComponent } from '../progress-bar-component/progress-bar.component';
import { ScrollBarDirective } from '../scroll-bar-component/scroll-bar.directive';

interface Share {
  fraction: number;
  detail: string;
}

interface HosterRow {
  name: string;
  data: Share;
  links: Share;
}

const REFRESH_MS: number = 5 * 60_000;

function share(usage: Usage, format: (amount: number) => string): Share {
  return {
    fraction: usage.value > 0 ? usage.current / usage.value : 0,
    detail: `${format(usage.current)} of ${format(usage.value)}`
  };
}

@Component({
  selector: 'app-account-panel',
  templateUrl: './account-panel.component.html',
  styleUrls: ['./account-panel.component.scss'],
  imports: [MatButtonModule, MatIconModule, ProgressBarComponent, ScrollBarDirective],
  host: { '(document:visibilitychange)': 'catchUp()' }
})
export class AccountPanelComponent {

  private readonly service: AccountService = inject(AccountService);
  private readonly notifications: NotificationService = inject(NotificationService);
  private readonly dialog: MatDialog = inject(MatDialog);

  // Only matters where the panel is folded, which the style sheet decides by the width of the screen
  private readonly shown: WritableSignal<boolean> = signal(false);
  private readonly detailsShown: WritableSignal<boolean> = signal(false);
  private readonly working: WritableSignal<boolean> = signal(false);

  protected readonly account: Signal<Account | null> = this.service.account;
  protected readonly error: Signal<string> = this.service.error;
  protected readonly loading: Signal<boolean> = this.service.loading;

  protected readonly open: Signal<boolean> = this.shown.asReadonly();
  protected readonly detailsOpen: Signal<boolean> = this.detailsShown.asReadonly();
  protected readonly removing: Signal<boolean> = this.working.asReadonly();

  protected readonly plan: Signal<string> = computed((): string => {
    const account: Account | null = this.account();

    return account ? planLabel(account) : '';
  });

  protected readonly tone: Signal<Tone> = computed((): Tone => {
    const account: Account | null = this.account();

    return account ? planTone(account) : 'neutral';
  });

  protected readonly usage: Signal<number> = computed((): number => (this.account()?.limits.usagePercent.current ?? 0) / 100);

  protected readonly reset: Signal<string> = computed((): string =>
    `resets in ${formatDuration(this.account()?.limits.nextResetSeconds.value ?? 0)}`);

  protected readonly hosters: Signal<HosterRow[]> = computed((): HosterRow[] =>
    (this.account()?.limits.hosters ?? []).map((hoster: HosterLimit): HosterRow => ({
      name: hosterName(hoster.name),
      data: share(hoster.daySize, formatBytes),
      links: share(hoster.dayCount, String)
    })));

  protected readonly details: Signal<AccountDetail[]> = computed((): AccountDetail[] => {
    const account: Account | null = this.account();

    return account ? accountDetails(account) : [];
  });

  constructor() {
    void this.service.load();

    const timer: ReturnType<typeof setInterval> = setInterval((): void => this.catchUp(), REFRESH_MS);
    inject(DestroyRef).onDestroy((): void => clearInterval(timer));
  }

  // A hidden tab asks nothing, so that its requests do not stand in the way of new links
  protected catchUp(): void {
    if (!document.hidden) void this.service.load();
  }

  protected refresh(): void {
    void this.service.load(true);
  }

  protected toggle(): void {
    this.shown.update((shown: boolean): boolean => !shown);
  }

  protected toggleDetails(): void {
    this.detailsShown.update((shown: boolean): boolean => !shown);
  }

  protected async removeLinks(): Promise<void> {
    const confirmed: boolean = await ConfirmActionDialogComponent.confirm(this.dialog, {
      title: 'Remove all links?',
      message: 'Every link of your Debrid-Link account is removed, also those made on its website or by other programs. This cannot be undone. Downloads that are still running may need new links, which count against the daily limit.',
      confirmLabel: 'Remove all links'
    });

    if (!confirmed) return;

    this.working.set(true);

    try {
      const removed: number = await this.service.removeLinks();

      this.notifications.success(`${removed} ${removed === 1 ? 'link' : 'links'} removed from Debrid-Link.`);
      await this.service.load(true);
    } catch (error: unknown) {
      this.notifications.failure(errorMessage(error, 'The links could not be removed.'));
      this.notifications.warning('Some links may already be removed.');
    } finally {
      this.working.set(false);
    }
  }
}
import { Service, signal, Signal, WritableSignal } from '@angular/core';
import { Account } from '../data/account';
import { ApiService } from './api.service';
import { errorMessage } from './http-error';

// Opening the page again within this time keeps what is there, so moving between pages does not ask Debrid-Link
const FRESH_MS: number = 60_000;

@Service()
export class AccountService extends ApiService {

  private readonly current: WritableSignal<Account | null> = signal<Account | null>(null);
  private readonly failed: WritableSignal<string> = signal('');
  private readonly pending: WritableSignal<boolean> = signal(false);

  private loadedAt: number = 0;

  readonly account: Signal<Account | null> = this.current.asReadonly();
  readonly error: Signal<string> = this.failed.asReadonly();
  readonly loading: Signal<boolean> = this.pending.asReadonly();

  constructor() {
    super('account');
  }

  async load(force: boolean = false): Promise<void> {
    if (this.pending() || (!force && Date.now() - this.loadedAt < FRESH_MS)) return;

    this.pending.set(true);

    try {
      this.current.set(await this.get<Account>());
      this.failed.set('');
    } catch (error: unknown) {
      this.failed.set(errorMessage(error, 'The account could not be read.'));
    } finally {
      this.loadedAt = Date.now();
      this.pending.set(false);
    }
  }

  removeLinks(): Promise<number> {
    return this.delete<number>('links');
  }
}
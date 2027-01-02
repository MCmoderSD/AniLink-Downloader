import { Tone } from './download';

export type AccountType = 'Free' | 'Premium' | 'LifetimePremium';

export interface Usage {
  current: number;
  value: number;
}

export interface HosterLimit {
  name: string | null;
  daySize: Usage;
  dayCount: Usage;
}

// The limits as Debrid-Link names them: the usage is in current, the seconds until the reset are in value
export interface DownloaderLimits {
  usagePercent: Usage;
  nextResetSeconds: Usage;
  hosters: HosterLimit[];
}

export interface AccountSettings {
  https: boolean;
  themeDark: boolean;
  hideOldLinks: boolean;
  cdn: string | null;
  twofaType: string | null;
  emailsNews: boolean;
  emailsAccount: boolean;
  emailsSupport: boolean;
  ipVersion: string | null;
}

export interface Account {
  username: string;
  email: string;
  emailVerified: boolean;
  accountType: AccountType;
  premiumSecondsLeft: number;
  points: number;
  registerDate: string;
  settings: AccountSettings;
  limits: DownloaderLimits;
}

export interface AccountDetail {
  label: string;
  value: string;
}

// The hosts that Debrid-Link shows under another name than the one it sends, which DebridLinkSharp does not read
const HOSTER_NAMES: Record<string, string> = {
  _other_: 'Other hosts',
  ddl: 'DDownload',
  fileal: 'File.al',
  goloady: 'Jumploads',
  wdupload: 'EmLoad',
  worldfiles: 'World-files'
};

const SETTING_NAMES: Record<string, string> = {
  auto: 'Auto',
  direct: 'Direct',
  cloudflare: 'Cloudflare',
  scaleway: 'Scaleway',
  v4: 'IPv4',
  email: 'Email',
  otp: 'One-time code'
};

const DAY: number = 86400;

// Premium that runs out within a week is worth a warning
const SOON: number = 7 * DAY;

export function hosterName(name: string | null): string {
  if (!name) return 'Unknown host';

  return HOSTER_NAMES[name] ?? name.charAt(0).toUpperCase() + name.slice(1);
}

export function formatDuration(seconds: number): string {
  const left: number = Math.max(0, seconds);
  const days: number = Math.floor(left / DAY);
  if (days > 0) return `${days} ${days === 1 ? 'day' : 'days'}`;

  const hours: number = Math.floor(left / 3600);
  const minutes: number = Math.floor((left % 3600) / 60);

  return hours > 0 ? `${hours}h ${minutes}m` : `${minutes}m`;
}

export function planLabel(account: Account): string {
  if (account.accountType === 'LifetimePremium') return 'Lifetime premium';
  if (account.accountType === 'Premium') return `Premium · ${formatDuration(account.premiumSecondsLeft)} left`;

  return 'Free account';
}

export function planTone(account: Account): Tone {
  if (account.accountType === 'Free') return 'warning';
  if (account.accountType === 'Premium' && account.premiumSecondsLeft < SOON) return 'warning';

  return 'success';
}

function setting(value: string | null): string {
  return value ? SETTING_NAMES[value] ?? value : '–';
}

function onOff(on: boolean): string {
  return on ? 'On' : 'Off';
}

export function accountDetails(account: Account): AccountDetail[] {
  const settings: AccountSettings = account.settings;

  return [
    { label: 'User', value: account.username },
    { label: 'Email', value: account.emailVerified ? account.email : `${account.email} (not verified)` },
    { label: 'Points', value: `${account.points}` },
    { label: 'Registered', value: account.registerDate },
    { label: 'CDN', value: setting(settings.cdn) },
    { label: 'IP version', value: setting(settings.ipVersion) },
    { label: 'Two-factor login', value: setting(settings.twofaType) },
    { label: 'HTTPS', value: onOff(settings.https) },
    { label: 'Dark theme', value: onOff(settings.themeDark) },
    { label: 'Hide old links', value: onOff(settings.hideOldLinks) },
    { label: 'News emails', value: onOff(settings.emailsNews) },
    { label: 'Account emails', value: onOff(settings.emailsAccount) },
    { label: 'Support emails', value: onOff(settings.emailsSupport) }
  ];
}
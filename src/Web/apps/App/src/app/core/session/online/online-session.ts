import {
  createApiClient,
  createBrowserSession,
  sessionMiddleware,
  type ApiClient,
  type BrowserSession,
  type BrowserSessionOptions,
  type components,
} from '@haversack/api-client';
import type { RestoreOutcome, SessionPort, SignInOutcome } from '../ports/session.port';
import { SignedInMarker } from '../services/signed-in-marker';

type LoginResponse = components['schemas']['LoginResponse'];

export class OnlineSession implements SessionPort {
  private readonly marker = new SignedInMarker();
  private readonly session: BrowserSession;
  private readonly api: ApiClient;

  constructor(options: BrowserSessionOptions = {}) {
    this.session = createBrowserSession(options);
    this.api = createApiClient({ ...options, middleware: [sessionMiddleware(this.session)] });
    this.session.onChange((signedIn) => {
      if (!signedIn) {
        this.marker.clear();
      }
    });
  }

  async restore(): Promise<RestoreOutcome> {
    if (!this.marker.has()) {
      return 'signedOut';
    }

    const outcome = await this.session.refresh();

    if (outcome === 'refused') {
      this.marker.clear();
      return 'signedOut';
    }

    return outcome;
  }

  async signIn(email: string, password: string): Promise<SignInOutcome> {
    const answer = await this.api.POST('/api/v1/auth/login', { body: { email, password } }).catch(() => undefined);

    if (answer === undefined) {
      return 'unavailable';
    }

    return answer.response.ok ? this.signedInBy(answer.data) : outcomeOfRefusal(answer.response.status);
  }

  async signOut(): Promise<void> {
    this.marker.clear();
    await this.session.signOut();
  }

  onSignedOut(listener: () => void): () => void {
    const stopHearingOtherTabs = this.marker.onCleared(() => {
      const held = this.session.isSignedIn();
      this.session.forget();
      if (!held) {
        listener();
      }
    });
    const stopHearingSession = this.session.onChange((signedIn) => {
      if (!signedIn) {
        listener();
      }
    });

    return () => {
      stopHearingOtherTabs();
      stopHearingSession();
    };
  }

  private signedInBy(answer: LoginResponse | undefined): SignInOutcome {
    if (answer?.status === 'twoFactorRequired') {
      return 'twoFactorRequired';
    }

    if (answer?.status !== 'authenticated') {
      return 'unavailable';
    }

    this.session.signedIn(answer.tokens);
    this.marker.set();
    return 'signedIn';
  }
}

function outcomeOfRefusal(status: number): SignInOutcome {
  switch (status) {
    case 400:
    case 401:
      return 'refused';
    case 429:
      return 'tooManyRequests';
    default:
      return 'unavailable';
  }
}

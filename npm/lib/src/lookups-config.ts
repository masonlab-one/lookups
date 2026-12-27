import { InjectionToken } from '@angular/core';
import type { LookupsOptions } from './lookups-options';

/** The options `provideLookups` was given. */
export const LOOKUPS_CONFIG = new InjectionToken<LookupsOptions>('LOOKUPS_CONFIG');

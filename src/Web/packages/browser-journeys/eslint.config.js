import { typescriptConfig } from '@haversack/eslint-config';
import { globalIgnores } from 'eslint/config';

export default [globalIgnores(['test-results/', 'playwright-report/']), ...typescriptConfig(import.meta.dirname)];

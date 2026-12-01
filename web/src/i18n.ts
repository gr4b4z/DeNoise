import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import en from './locales/en.json';

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en } },
  lng: 'en',
  fallbackLng: 'en',
  // {{product}} is the white-label product name (ADR-19); app/branding.tsx replaces it once /auth/branding answers.
  interpolation: { escapeValue: false, defaultVariables: { product: 'DeNoise' } },
});

export default i18n;

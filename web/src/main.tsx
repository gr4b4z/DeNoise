import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { TooltipProvider } from '@radix-ui/react-tooltip';
import './index.css';
import './i18n';
import { queryClient } from './app/queryClient';
import { router } from './app/router';
import { applyStoredPreferences } from './app/preferences';
import { BrandingEffect } from './app/BrandMark';
import { bootstrapBranding } from './app/branding';

applyStoredPreferences();
bootstrapBranding(queryClient);

const container = document.getElementById('root');
if (!container) throw new Error('root element missing');

createRoot(container).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <BrandingEffect />
      <TooltipProvider delayDuration={300}>
        <RouterProvider router={router} />
      </TooltipProvider>
    </QueryClientProvider>
  </StrictMode>,
);

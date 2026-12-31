import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './vinacore-ui/styles/vinacore-responsive.css';
import '@fontsource-variable/space-grotesk/wght.css';
import './index.css';
import App, { SsoGate } from './App.jsx';
import { VinaI18nProvider } from './vinacore-ui';
import {classifyVhlssReviewOwner} from './components/atlasVhlssReviewOwner.mjs';
import AtlasVhlssReviewEntry from './components/AtlasVhlssReviewEntry.jsx';

const entryOwner=classifyVhlssReviewOwner(window.location);
createRoot(document.getElementById('root')).render(
  <StrictMode>
    {entryOwner==='LEGACY' ? <VinaI18nProvider>
      <App />
    </VinaI18nProvider> : <SsoGate>{session=><AtlasVhlssReviewEntry session={session} entryOwner={entryOwner}/>}</SsoGate>}
  </StrictMode>
);

import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './vinacore-ui/styles/vinacore-responsive.css';
import '@fontsource-variable/space-grotesk/wght.css';
import './index.css';
import App from './App.jsx';
import { VinaI18nProvider } from './vinacore-ui';

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <VinaI18nProvider>
      <App />
    </VinaI18nProvider>
  </StrictMode>
);

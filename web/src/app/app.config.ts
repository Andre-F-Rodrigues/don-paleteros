import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { TitleStrategy, provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { idiomaInterceptor } from './idioma/idioma.interceptor';
import { TituloNoIdioma } from './idioma/titulo-no-idioma';
import { sessaoInterceptor } from './sessao/sessao.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    { provide: TitleStrategy, useClass: TituloNoIdioma },
    provideHttpClient(withInterceptors([idiomaInterceptor, sessaoInterceptor])),
    // O padrão; as telas passam o locale do idioma escolhido (idioma/idioma.ts) aos pipes de data e número.
    { provide: LOCALE_ID, useValue: 'es-ES' },
  ],
};

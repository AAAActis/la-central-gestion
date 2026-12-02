import { TestBed } from '@angular/core/testing';
import { Marca } from './marca';

describe('Marca · el logo', () => {
  for (const variante of ['completa', 'compacta'] as const) {
    it(`${variante} · el archivo carga, dice qué es y no se estira`, async () => {
      const fixture = TestBed.createComponent(Marca);
      fixture.componentRef.setInput('variante', variante);
      document.body.appendChild(fixture.nativeElement);
      fixture.detectChanges();
      const logo = (fixture.nativeElement as HTMLElement).querySelector<HTMLImageElement>(`img.logo.${variante}`)!;

      await logo.decode(); // falla si el archivo no se publica

      expect(logo.alt).toBe('La Central Repuestos');
      // Los atributos reservan la proporción antes de que cargue: tienen que ser las del archivo.
      expect(logo.getAttribute('width')).toBe(String(logo.naturalWidth));
      expect(logo.getAttribute('height')).toBe(String(logo.naturalHeight));
      const { width, height } = logo.getBoundingClientRect();
      expect(width / height).toBeCloseTo(logo.naturalWidth / logo.naturalHeight, 1);
      (fixture.nativeElement as HTMLElement).remove();
    });
  }
});

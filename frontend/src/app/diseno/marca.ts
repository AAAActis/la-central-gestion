import { Component, input } from '@angular/core';

/**
 * La marca de La Central: el logo original, recortado de la pieza con panal (SISTEMA-VISUAL.md §6).
 * Es blanco y rojo: va siempre sobre fondo oscuro. Completa en la pantalla de acceso, compacta en el marco.
 */
@Component({
  selector: 'app-marca',
  // width y height son los del archivo: reservan la proporción y el logo nunca se estira.
  template: `
    <img class="logo" [class.completa]="variante() === 'completa'" [class.compacta]="variante() === 'compacta'"
         src="logo-la-central.png" width="900" height="304" alt="La Central Repuestos" />
  `,
})
export class Marca {
  readonly variante = input<'completa' | 'compacta'>('compacta');
}

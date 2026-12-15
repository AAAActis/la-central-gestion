import { exactoArticulo, exactoCliente, exactoProveedor } from './codigo-exacto';

describe('Código exacto · HU-FCO-06 CA-002, CA-003 y CA-009', () => {
  const p = (codigo: string) => ({ codigo });
  const a = (codigoInterno: string) => ({ codigoInterno });

  it('«35» elige al proveedor 00035 aunque venga detrás de otros que lo contienen', () => {
    expect(exactoProveedor([p('00350'), p('00135'), p('00035')], ' 35 ')).toEqual(p('00035'));
  });

  it('escrito con ceros, elige igual al proveedor guardado sin ellos', () => {
    expect(exactoProveedor([p('35')], '00035')).toEqual(p('35'));
  });

  it('con 035 y 00035 no elige a ninguno', () => {
    expect(exactoProveedor([p('035'), p('00035')], '35')).toBeNull();
  });

  it('sin proveedor exacto no elige', () => {
    expect(exactoProveedor([p('00350')], '35')).toBeNull();
    expect(exactoProveedor([], '35')).toBeNull();
  });

  it('elige el artículo de código interno exacto, sin espacios ni mayúsculas de por medio', () => {
    expect(exactoArticulo([a('A-1000'), a(' A-100 ')], ' a-100 ')).toEqual(a(' A-100 '));
  });

  it('elige el artículo guardado en minúsculas: el importado no pasó por la normalización', () => {
    expect(exactoArticulo([a('ab-100')], 'AB-100')).toEqual(a('ab-100'));
  });

  it('en proveedores con letras en el código, las mayúsculas no cuentan', () => {
    expect(exactoProveedor([p('AB12')], 'ab12')).toEqual(p('AB12'));
  });

  it('en proveedores se quitan los ceros aunque haya letras, como en su API', () => {
    expect(exactoProveedor([p('0A1')], 'A1')).toEqual(p('0A1'));
  });

  it('en clientes los ceros no cuentan si el código es un número', () => {
    expect(exactoCliente([p('11'), p('00001')], ' 1 ')).toEqual(p('00001'));
    expect(exactoCliente([p('00001'), p('1')], '1')).toBeNull();
    expect(exactoCliente([p('105')], '15')).toBeNull();
  });

  it('en clientes, con letras no se quitan ceros: «A1» y «0A1» son códigos distintos', () => {
    expect(exactoCliente([p('0A1'), p('A1')], 'a1')).toEqual(p('A1'));
    expect(exactoCliente([p('A1'), p('0A1')], '0a1')).toEqual(p('0A1'));
    expect(exactoCliente([p('0A1')], 'A1')).toBeNull();
    expect(exactoCliente([p('1A')], '01A')).toBeNull();
  });

  it('en clientes, «35» elige al 00035: se quitan todos los ceros, no solo ante un dígito', () => {
    expect(exactoCliente([p('00035')], '35')).toEqual(p('00035'));
  });

  it('sin texto no se elige un código de puros ceros, ni en clientes ni en proveedores', () => {
    expect(exactoCliente([p('000')], '')).toBeNull();
    expect(exactoProveedor([p('000')], '')).toBeNull();
  });

  it('en proveedores solo se quitan los ceros de la izquierda: «15» no elige al 105', () => {
    expect(exactoProveedor([p('105')], '15')).toBeNull();
  });

  it('sin código interno exacto no elige artículo', () => {
    expect(exactoArticulo([a('A-1000')], 'A-100')).toBeNull();
  });

  it('en artículos los ceros a la izquierda sí cuentan', () => {
    expect(exactoArticulo([a('00035')], '35')).toBeNull();
  });
});

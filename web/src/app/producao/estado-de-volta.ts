/**
 * O que uma tela manda a "Hoy" dizer ao voltar ("Mango terminado: 92 paletas."), no state da navegação:
 * router.navigate(['/'], { state: { aviso } }). A "Hoy" mostra uma vez e tira do histórico.
 */
export interface EstadoDeVolta {
  aviso?: string;
}

import { Component, ElementRef, forwardRef, input, signal, viewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { textos } from '../idioma/idioma';

/**
 * Campo de senha com "Mostrar": de luva ou sem os óculos, ver o que digitou evita a terceira tentativa (e o
 * bloqueio de 15 minutos). Escondida por padrão; o botão diz o que vai acontecer ("Mostrar" / "Ocultar").
 */
@Component({
  selector: 'app-campo-de-senha',
  imports: [MatFormFieldModule, MatInputModule],
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => CampoDeSenha), multi: true },
  ],
  template: `
    @let t = textos().comum;
    <mat-form-field appearance="outline" class="campo">
      <mat-label>{{ rotulo() }}</mat-label>
      <input
        #entrada
        matInput
        [type]="visivel() ? 'text' : 'password'"
        [attr.autocomplete]="autocomplete()"
        [attr.aria-label]="rotulo()"
        autocapitalize="off"
        spellcheck="false"
        [value]="valor()"
        [disabled]="desativado()"
        (input)="digitar($any($event.target).value)"
        (blur)="aoTocar()"
      />
      <button
        matSuffix
        type="button"
        class="mostrar"
        [attr.aria-pressed]="visivel()"
        [attr.aria-label]="visivel() ? t.ocultarSenha : t.mostrarSenha"
        (click)="visivel.set(!visivel())"
      >
        {{ visivel() ? t.ocultar : t.mostrar }}
      </button>
      @if (dica()) {
        <mat-hint>{{ dica() }}</mat-hint>
      }
    </mat-form-field>
  `,
  styles: `
    :host {
      display: block;
    }
    .campo {
      width: 100%;
    }
    .mostrar {
      min-height: 44px;
      min-width: 84px;
      margin-right: 6px;
      padding: 0 10px;
      border: 0;
      border-radius: 10px;
      background: var(--dp-verde-claro);
      color: var(--dp-verde);
      font: inherit;
      font-size: 1rem;
      font-weight: 700;
      cursor: pointer;
    }
  `,
})
export class CampoDeSenha implements ControlValueAccessor {
  readonly rotulo = input.required<string>();
  readonly autocomplete = input('current-password');
  readonly dica = input('');

  protected readonly textos = textos;
  protected readonly visivel = signal(false);
  protected readonly valor = signal('');
  protected readonly desativado = signal(false);

  private readonly entrada = viewChild<ElementRef<HTMLInputElement>>('entrada');

  private aoMudar: (valor: string) => void = () => undefined;
  protected aoTocar: () => void = () => undefined;

  writeValue(valor: string | null): void {
    this.valor.set(valor ?? '');
    // Direto no campo também: se o formulário limpar logo depois de a pessoa digitar, antes de a tela se
    // redesenhar, o binding acharia que nada mudou e o texto ficaria lá.
    const campo = this.entrada()?.nativeElement;
    if (campo) {
      campo.value = valor ?? '';
    }
  }

  registerOnChange(funcao: (valor: string) => void): void {
    this.aoMudar = funcao;
  }

  registerOnTouched(funcao: () => void): void {
    this.aoTocar = funcao;
  }

  setDisabledState(desativado: boolean): void {
    this.desativado.set(desativado);
  }

  protected digitar(valor: string): void {
    this.valor.set(valor);
    this.aoMudar(valor);
  }
}

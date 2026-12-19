import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AvatarPreview } from '../features/avatar/AvatarPreview';
import type {
  AvatarAppearance,
  AvatarCatalog,
  AvatarItem,
  AvatarSlot,
  AvatarState,
  UpdateAvatarInput,
} from '../features/avatar/avatar-api';
import { getAvatarCatalog, getMyAvatarState, updateMyAvatar } from '../features/avatar/avatar-api';
import { useCurrentUser } from '../features/auth/auth-hooks';
import { ApiError } from '../lib/api-client';

const slotTabs: { slot: AvatarSlot; label: string }[] = [
  { slot: 'body', label: 'Cuerpo' },
  { slot: 'face', label: 'Rostro' },
  { slot: 'outfit', label: 'Traje' },
  { slot: 'hat', label: 'Sombrero' },
  { slot: 'accessory', label: 'Accesorio' },
  { slot: 'backpack', label: 'Mochila' },
  { slot: 'effect', label: 'Efecto' },
];

const materialLabels: Record<string, string> = {
  matte: 'Mate',
  glossy: 'Brillante',
  metallic: 'Metálico',
};

const animationLabels: Record<string, string> = {
  idle: 'Reposo',
  wave: 'Saludo',
  bounce: 'Rebote',
};

const optionalSlots = new Set<AvatarSlot>(['hat', 'accessory', 'backpack', 'effect']);

type EquippedField =
  | 'bodyItemId'
  | 'faceItemId'
  | 'outfitItemId'
  | 'hatItemId'
  | 'accessoryItemId'
  | 'backpackItemId'
  | 'effectItemId';

const slotFields: Record<AvatarSlot, EquippedField> = {
  body: 'bodyItemId',
  face: 'faceItemId',
  outfit: 'outfitItemId',
  hat: 'hatItemId',
  accessory: 'accessoryItemId',
  backpack: 'backpackItemId',
  effect: 'effectItemId',
};

function toInput(avatar: AvatarAppearance): UpdateAvatarInput {
  return {
    bodyItemId: avatar.bodyItemId,
    faceItemId: avatar.faceItemId,
    outfitItemId: avatar.outfitItemId,
    hatItemId: avatar.hatItemId,
    accessoryItemId: avatar.accessoryItemId,
    backpackItemId: avatar.backpackItemId,
    effectItemId: avatar.effectItemId,
    bodyColor: avatar.bodyColor,
    outfitColor: avatar.outfitColor,
    material: avatar.material,
    animation: avatar.animation,
  };
}

function appearanceKey(avatar: AvatarAppearance): string {
  const input = toInput(avatar);
  return JSON.stringify(input);
}

interface EditorProps {
  catalog: AvatarCatalog;
  initialState: AvatarState;
}

function AvatarEditor({ catalog, initialState }: EditorProps) {
  const [draft, setDraft] = useState<AvatarAppearance>(initialState.avatar);
  const [activeSlot, setActiveSlot] = useState<AvatarSlot>('body');
  const queryClient = useQueryClient();
  const inventory = new Set(initialState.inventoryItemIds);
  const itemsById = new Map(catalog.items.map((item) => [item.id, item]));

  const mutation = useMutation({
    mutationFn: (input: UpdateAvatarInput) => updateMyAvatar(input),
    onSuccess: (updated) => {
      setDraft(updated);
      queryClient.setQueryData<AvatarState>(['avatar', 'me'], (current) =>
        current ? { ...current, avatar: updated } : current,
      );
    },
  });

  const fieldErrors = mutation.error instanceof ApiError ? mutation.error.fieldErrors : {};
  const generalError =
    mutation.error instanceof ApiError && Object.keys(mutation.error.fieldErrors).length === 0
      ? mutation.error.message
      : mutation.error && !(mutation.error instanceof ApiError)
        ? 'No se pudo guardar el avatar. Inténtalo de nuevo.'
        : null;

  const isDirty = appearanceKey(draft) !== appearanceKey(initialState.avatar);
  const slotItems = catalog.items.filter((item) => item.slot === activeSlot);
  const ownedCount = catalog.items.filter((item) => inventory.has(item.id)).length;

  function codeOf(id: string | null): string | null {
    return id ? (itemsById.get(id)?.code ?? null) : null;
  }

  function selectItem(item: AvatarItem) {
    if (!inventory.has(item.id)) {
      return;
    }

    const field = slotFields[item.slot];
    setDraft((current) => ({ ...current, [field]: item.id }));
    mutation.reset();
  }

  function clearOptionalSlot(slot: AvatarSlot) {
    const field = slotFields[slot];
    setDraft((current) => ({ ...current, [field]: null }));
    mutation.reset();
  }

  function handleSave() {
    mutation.mutate(toInput(draft));
  }

  function handleDiscard() {
    setDraft(initialState.avatar);
    mutation.reset();
  }

  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,0.85fr)_minmax(0,1.15fr)] lg:items-start">
      <aside className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft lg:sticky lg:top-24 sm:p-8">
        <div className="flex items-center justify-between gap-3">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Vista previa</p>
            <h2 className="mt-1 font-display text-2xl font-semibold tracking-tight">Tu personaje</h2>
          </div>
          <span className="rounded-full border border-ink/10 bg-paper/70 px-2.5 py-1 text-[10px] font-bold uppercase tracking-wide text-ink/60">
            {ownedCount}/{catalog.items.length} desbloqueados
          </span>
        </div>

        <div className="mt-4 rounded-[1.75rem] bg-[radial-gradient(circle_at_50%_20%,rgba(37,99,235,0.10),transparent_65%)] px-2 py-4">
          <AvatarPreview
            bodyCode={codeOf(draft.bodyItemId) ?? 'body-round'}
            faceCode={codeOf(draft.faceItemId) ?? 'face-smile'}
            outfitCode={codeOf(draft.outfitItemId) ?? 'outfit-explorer'}
            hatCode={codeOf(draft.hatItemId)}
            accessoryCode={codeOf(draft.accessoryItemId)}
            backpackCode={codeOf(draft.backpackItemId)}
            effectCode={codeOf(draft.effectItemId)}
            bodyColor={draft.bodyColor}
            outfitColor={draft.outfitColor}
            material={draft.material}
            animation={draft.animation}
          />
        </div>

        <div className="mt-5 space-y-4">
          <div>
            <p className="text-sm font-bold text-ink">Color de cuerpo</p>
            <div className="mt-2 flex flex-wrap gap-2" role="group" aria-label="Color de cuerpo">
              {catalog.palette.map((color) => (
                <button
                  key={`body-${color}`}
                  type="button"
                  aria-label={`Color de cuerpo ${color}`}
                  aria-pressed={draft.bodyColor === color}
                  onClick={() => {
                    setDraft((current) => ({ ...current, bodyColor: color }));
                    mutation.reset();
                  }}
                  className={`h-9 w-9 rounded-full border-2 transition ${
                    draft.bodyColor === color
                      ? 'scale-110 border-ink shadow-md'
                      : 'border-ink/15 hover:scale-105'
                  }`}
                  style={{ backgroundColor: color }}
                />
              ))}
            </div>
            {fieldErrors.bodyColor ? (
              <p role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.bodyColor[0]}
              </p>
            ) : null}
          </div>

          <div>
            <p className="text-sm font-bold text-ink">Color de traje</p>
            <div className="mt-2 flex flex-wrap gap-2" role="group" aria-label="Color de traje">
              {catalog.palette.map((color) => (
                <button
                  key={`outfit-${color}`}
                  type="button"
                  aria-label={`Color de traje ${color}`}
                  aria-pressed={draft.outfitColor === color}
                  onClick={() => {
                    setDraft((current) => ({ ...current, outfitColor: color }));
                    mutation.reset();
                  }}
                  className={`h-9 w-9 rounded-full border-2 transition ${
                    draft.outfitColor === color
                      ? 'scale-110 border-ink shadow-md'
                      : 'border-ink/15 hover:scale-105'
                  }`}
                  style={{ backgroundColor: color }}
                />
              ))}
            </div>
            {fieldErrors.outfitColor ? (
              <p role="alert" className="mt-2 text-xs font-semibold text-danger">
                {fieldErrors.outfitColor[0]}
              </p>
            ) : null}
          </div>

          <div>
            <p className="text-sm font-bold text-ink">Material</p>
            <div className="mt-2 flex flex-wrap gap-2">
              {catalog.materials.map((material) => (
                <button
                  key={material}
                  type="button"
                  aria-pressed={draft.material === material}
                  onClick={() => {
                    setDraft((current) => ({ ...current, material }));
                    mutation.reset();
                  }}
                  className={`rounded-full px-3.5 py-2 text-xs font-bold transition ${
                    draft.material === material
                      ? 'bg-ink text-cream'
                      : 'border border-ink/15 bg-paper/60 text-ink/75 hover:border-ink/30'
                  }`}
                >
                  {materialLabels[material] ?? material}
                </button>
              ))}
            </div>
          </div>

          <div>
            <p className="text-sm font-bold text-ink">Animación</p>
            <div className="mt-2 flex flex-wrap gap-2">
              {catalog.animations.map((animation) => (
                <button
                  key={animation}
                  type="button"
                  aria-pressed={draft.animation === animation}
                  onClick={() => {
                    setDraft((current) => ({ ...current, animation }));
                    mutation.reset();
                  }}
                  className={`rounded-full px-3.5 py-2 text-xs font-bold transition ${
                    draft.animation === animation
                      ? 'bg-accent text-white'
                      : 'border border-ink/15 bg-paper/60 text-ink/75 hover:border-ink/30'
                  }`}
                >
                  {animationLabels[animation] ?? animation}
                </button>
              ))}
            </div>
          </div>
        </div>
      </aside>

      <section className="rounded-[2rem] border border-ink/10 bg-panel/85 p-6 shadow-soft sm:p-8">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Inventario modular</p>
            <h2 className="mt-1 font-display text-3xl font-semibold tracking-tight">Personaliza por piezas</h2>
          </div>
          {isDirty ? (
            <span className="rounded-full border border-danger/40 bg-danger/10 px-3 py-1 text-[11px] font-bold text-ink">
              Cambios sin guardar
            </span>
          ) : null}
        </div>

        <div
          role="tablist"
          aria-label="Categorías del avatar"
          className="mt-6 flex gap-2 overflow-x-auto pb-1"
        >
          {slotTabs.map((tab) => {
            const selected = activeSlot === tab.slot;
            return (
              <button
                key={tab.slot}
                type="button"
                role="tab"
                aria-selected={selected}
                onClick={() => setActiveSlot(tab.slot)}
                className={`shrink-0 rounded-full px-4 py-2 text-sm font-bold transition ${
                  selected
                    ? 'bg-ink text-cream'
                    : 'border border-ink/15 bg-paper/60 text-ink/70 hover:border-ink/30 hover:text-ink'
                }`}
              >
                {tab.label}
              </button>
            );
          })}
        </div>

        <div role="tabpanel" aria-label={`Opciones de ${activeSlot}`} className="mt-5">
          {generalError ? (
            <p
              role="alert"
              className="mb-4 rounded-2xl border border-danger/40 bg-danger/10 px-4 py-3 text-sm font-semibold text-ink"
            >
              {generalError}
            </p>
          ) : null}

          <div className="grid gap-3 sm:grid-cols-2">
            {optionalSlots.has(activeSlot) ? (
              <button
                type="button"
                aria-pressed={draft[slotFields[activeSlot]] === null}
                onClick={() => clearOptionalSlot(activeSlot)}
                className={`rounded-2xl border p-4 text-left transition ${
                  draft[slotFields[activeSlot]] === null
                    ? 'border-accent bg-accent/10'
                    : 'border-ink/10 bg-paper/50 hover:border-ink/25'
                }`}
              >
                <p className="text-sm font-bold text-ink">Ninguno</p>
                <p className="mt-1 text-xs leading-relaxed text-ink-soft">
                  Quitar este accesorio del personaje.
                </p>
              </button>
            ) : null}

            {slotItems.map((item) => {
              const owned = inventory.has(item.id);
              const selected = draft[slotFields[activeSlot]] === item.id;
              return (
                <button
                  key={item.id}
                  type="button"
                  disabled={!owned}
                  aria-pressed={selected}
                  data-item-code={item.code}
                  onClick={() => selectItem(item)}
                  className={`rounded-2xl border p-4 text-left transition ${
                    selected
                      ? 'border-accent bg-accent/10'
                      : owned
                        ? 'border-ink/10 bg-paper/50 hover:border-ink/25'
                        : 'cursor-not-allowed border-dashed border-ink/15 bg-ink/5 opacity-65'
                  }`}
                >
                  <div className="flex items-center justify-between gap-2">
                    <p className="text-sm font-bold text-ink">{item.name}</p>
                    {!owned ? (
                      <span className="rounded-full bg-ink/10 px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-ink/60">
                        Bloqueado
                      </span>
                    ) : selected ? (
                      <span className="rounded-full bg-accent px-2 py-0.5 text-[10px] font-bold uppercase tracking-wide text-white">
                        Equipado
                      </span>
                    ) : null}
                  </div>
                  <p className="mt-1 text-xs leading-relaxed text-ink-soft">{item.description}</p>
                </button>
              );
            })}
          </div>

          {(fieldErrors[slotFields[activeSlot]] ?? []).map((message) => (
            <p key={message} role="alert" className="mt-3 text-xs font-semibold text-danger">
              {message}
            </p>
          ))}
        </div>

        <div className="mt-7 flex flex-col gap-3 border-t border-ink/10 pt-5 sm:flex-row sm:items-center sm:justify-between">
          <div aria-live="polite">
            {mutation.isSuccess ? (
              <p role="status" className="text-sm font-semibold text-ink">
                Avatar guardado correctamente.
              </p>
            ) : (
              <p className="text-xs text-ink/60">
                Los cambios se guardan en tu cuenta y se aplicarán en las siguientes fases.
              </p>
            )}
          </div>
          <div className="flex flex-wrap gap-2">
            <button
              type="button"
              onClick={handleDiscard}
              disabled={!isDirty || mutation.isPending}
              className="rounded-full border border-ink/15 px-4 py-2.5 text-sm font-bold text-ink transition hover:border-ink/30 disabled:cursor-not-allowed disabled:opacity-50"
            >
              Descartar
            </button>
            <button
              type="button"
              onClick={handleSave}
              disabled={!isDirty || mutation.isPending}
              className="rounded-full bg-accent px-5 py-2.5 text-sm font-bold text-white transition hover:bg-accent-strong disabled:cursor-not-allowed disabled:opacity-55"
            >
              {mutation.isPending ? 'Guardando…' : 'Guardar apariencia'}
            </button>
          </div>
        </div>
      </section>
    </div>
  );
}

export function AvatarEditorPage() {
  const { data: user } = useCurrentUser();
  const catalogQuery = useQuery({
    queryKey: ['avatar', 'catalog'],
    queryFn: ({ signal }) => getAvatarCatalog(signal),
    staleTime: 5 * 60_000,
  });
  const stateQuery = useQuery({
    queryKey: ['avatar', 'me'],
    queryFn: ({ signal }) => getMyAvatarState(signal),
    enabled: Boolean(user),
  });

  const isPending = catalogQuery.isPending || stateQuery.isPending;
  const isError = catalogQuery.isError || stateQuery.isError;

  return (
    <section className="mx-auto max-w-6xl px-5 py-10 sm:px-8 sm:py-14">
      <div className="mb-8">
        <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent-text">Fase 2 · Avatares</p>
        <h1 className="mt-2 font-display text-4xl font-semibold tracking-tight sm:text-5xl">
          Editor de avatar
        </h1>
        <p className="mt-3 max-w-2xl text-sm leading-relaxed text-ink-soft sm:text-base">
          Combina cuerpo, rostro, traje, complementos y animaciones. Todo se compone por piezas y
          se guarda en tu cuenta.
        </p>
      </div>

      {isPending ? (
        <div className="grid gap-6 lg:grid-cols-2" role="status" aria-live="polite">
          <div className="rounded-[2rem] border border-ink/10 bg-panel/80 p-8 shadow-card">
            <p className="text-sm font-semibold text-ink-soft">Cargando tu avatar…</p>
            <div className="mx-auto mt-6 h-64 w-48 animate-pulse-soft rounded-[3rem] bg-ink/10" />
          </div>
          <div className="rounded-[2rem] border border-ink/10 bg-panel/80 p-8 shadow-card">
            <div className="h-5 w-1/2 animate-pulse-soft rounded-full bg-ink/10" />
            <div className="mt-5 grid gap-3 sm:grid-cols-2" aria-hidden="true">
              {Array.from({ length: 4 }).map((_, index) => (
                <div key={index} className="h-24 animate-pulse-soft rounded-2xl bg-ink/10" />
              ))}
            </div>
          </div>
        </div>
      ) : isError || !catalogQuery.data || !stateQuery.data ? (
        <div className="rounded-[2rem] border border-danger/40 bg-panel/85 p-8 shadow-card" role="alert">
          <h2 className="font-display text-3xl font-semibold tracking-tight">No pudimos cargar tu avatar.</h2>
          <p className="mt-3 text-sm leading-relaxed text-ink-soft">
            Comprueba la conexión con la API e inténtalo de nuevo.
          </p>
          <button
            type="button"
            onClick={() => {
              void catalogQuery.refetch();
              void stateQuery.refetch();
            }}
            className="mt-6 rounded-full bg-ink px-5 py-2.5 text-sm font-bold text-cream transition hover:bg-accent hover:text-white"
          >
            Reintentar
          </button>
        </div>
      ) : (
        <AvatarEditor catalog={catalogQuery.data} initialState={stateQuery.data} />
      )}
    </section>
  );
}

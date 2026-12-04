-- Taula de puntuacions de la classificació. Executar-ho un cop a Supabase → SQL Editor.
-- Qualsevol (clau pública) pot llegir i afegir puntuacions vàlides; ningú no en pot canviar ni esborrar.

create table public.puntuacions (
  id bigint generated always as identity primary key,
  usuari_id uuid not null,
  sobrenom text not null check (char_length(btrim(sobrenom)) between 1 and 20),
  activitat_id text not null check (char_length(activitat_id) between 1 and 60),
  examen int not null check (examen between 1 and 100),
  punts int not null,
  maxim int not null check (maxim between 1 and 300),
  creat timestamptz not null default now(),
  check (punts between 0 and maxim)
);

create index puntuacions_examen on public.puntuacions (activitat_id, examen);

alter table public.puntuacions enable row level security;

create policy "Tothom pot llegir" on public.puntuacions for select to anon using (true);
create policy "Tothom pot afegir" on public.puntuacions for insert to anon with check (true);

revoke all on public.puntuacions from anon, authenticated;
grant select on public.puntuacions to anon;
-- Només aquestes columnes: l'id i la data els posa la base de dades.
grant insert (usuari_id, sobrenom, activitat_id, examen, punts, maxim) on public.puntuacions to anon;

-- Krakatuk endless-mode leaderboard (Supabase → SQL Editor → Run).
-- Anyone may read the top and add a row; nobody may edit or delete (no policies for that).
create table if not exists public.scores (
  id         bigint generated always as identity primary key,
  name       text    not null check (char_length(name) between 1 and 16),
  score      integer not null check (score between 0 and 2000000),
  waves      integer not null check (waves between 0 and 500),
  created_at timestamptz not null default now()
);

create index if not exists scores_top on public.scores (score desc);

alter table public.scores enable row level security;

drop policy if exists "read top" on public.scores;
create policy "read top" on public.scores for select to anon using (true);

drop policy if exists "add score" on public.scores;
create policy "add score" on public.scores for insert to anon with check (true);

-- The project was created without "Grant API access to new tables automatically": grant it here.
grant usage on schema public to anon;
grant select (name, score, waves), insert (name, score, waves) on public.scores to anon;

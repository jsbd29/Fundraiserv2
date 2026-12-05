import { Link, useSearchParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import { CampaignCard } from '../components/CampaignCard';
import type { CampaignResponse } from '../types/api';

// TEMPORARY client-side search (until the back end gets ?search= in a later PR).
// "@name" searches only the owner's nickname, anything else searches title + description.
// "#tags" aren't supported: campaigns have no tags.
function matchesSearch(c: CampaignResponse, search: string): boolean {
    const q = search.toLowerCase();
    if (q.startsWith('@')) return c.ownerNickname.toLowerCase().includes(q.slice(1));
    return c.title.toLowerCase().includes(q) || c.description.toLowerCase().includes(q);
}

export function HomePage() {
    const [params] = useSearchParams();
    const search = params.get('search')?.trim() ?? '';

    const { data: allCampaigns, isLoading, isError, error } = useQuery({
        queryKey: ['campaigns'],
        queryFn: api.getCampaigns,
    });
    const campaigns = search ? allCampaigns?.filter((c) => matchesSearch(c, search)) : allCampaigns;

    if (isLoading) {
        return (
            <div className="py-12 text-center text-sm text-ink-muted">
                Loading campaigns...
            </div>
        );
    }

    if (isError) {
        return (
            <div className="alert-error">
                Failed to load campaigns: {(error as Error).message}
            </div>
        );
    }

    // Totals for the hero stats. reduce() adds up currentAmount across every campaign.
    const totalRaised = (allCampaigns ?? []).reduce((sum, c) => sum + c.currentAmount, 0);

    return (
        <div>
            {/* HERO: the page's single dark focal block (.card-deep, steel → lavender).
                The blurred circle is a decorative "light source" for depth. */}
            <section className="card card-deep relative mb-8 p-6 sm:mb-10 sm:p-10">
                <div
                    aria-hidden
                    className="pointer-events-none absolute -right-16 -top-20 h-64 w-64 rounded-full bg-accent-400/40 blur-3xl"
                />

                <p className="eyebrow text-white">Community fundraising</p>
                <h1 className="h-page mt-2 text-white">Active Fundraisers</h1>
                <p className="mt-2 max-w-lg text-sm text-white/75">
                    Support community projects or start your own campaign.
                </p>

                <div className="mt-6 flex flex-wrap items-center gap-3">
                    {/* Small frosted stat pills */}
                    <span className="chip chip-on-dark px-4 py-1.5 text-sm">
                        {allCampaigns?.length ?? 0} campaigns
                    </span>
                    <span className="chip chip-on-dark px-4 py-1.5 text-sm">
                        ${totalRaised.toLocaleString()} raised
                    </span>
                    {/* Full-width on phones (easy to tap), pushed to the right from sm up */}
                    <Link to="/campaigns/new" className="btn btn-accent w-full sm:ml-auto sm:w-auto">
                        + Start a campaign
                    </Link>
                </div>
            </section>

            <h2 className="eyebrow mb-4">
                {search ? `Results for “${search}”` : 'Browse campaigns'}
            </h2>

            {search && (
                <p className="-mt-2 mb-4 text-sm text-ink-muted" aria-live="polite">
                    {campaigns?.length ?? 0} found ·{' '}
                    <Link to="/browse" className="font-semibold text-accent-600 underline dark:text-accent-300">
                        Clear search
                    </Link>
                </p>
            )}

            {search && campaigns?.length === 0 ? (
                <p className="py-8 text-center text-ink-muted">No fundraisers match your search.</p>
            ) : !campaigns || campaigns.length === 0 ? (
                // "Empty state" card, like the one in the design: centred icon + muted text + CTA
                <div className="card mx-auto max-w-md p-8 text-center sm:p-12">
                    <div aria-hidden className="mx-auto grid h-14 w-14 place-items-center rounded-full bg-glass/60 text-2xl shadow-glass-sm">
                        🌱
                    </div>
                    <p className="mt-4 font-semibold text-ink">Empty here, for now</p>
                    <p className="mt-1 text-sm text-ink-muted">No campaigns have been created yet.</p>
                    <Link to="/campaigns/new" className="btn btn-primary mt-6">
                        Create the first campaign
                    </Link>
                </div>
            ) : (
                // 1 column on phones, 2 from sm (640px, large phones / tablets), 3 from lg (1024px, desktops)
                <div className="grid gap-4 sm:grid-cols-2 sm:gap-6 lg:grid-cols-3">
                    {campaigns.map((campaign) => (
                        <CampaignCard key={campaign.id} campaign={campaign} />
                    ))}
                </div>
            )}
        </div>
    );
}


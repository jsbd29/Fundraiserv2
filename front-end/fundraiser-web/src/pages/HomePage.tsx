import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import { CampaignCard } from '../components/CampaignCard';

export function HomePage() {
    const { data: campaigns, isLoading, isError, error } = useQuery({
        queryKey: ['campaigns'],
        queryFn: api.getCampaigns,
    });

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
    const totalRaised = (campaigns ?? []).reduce((sum, c) => sum + c.currentAmount, 0);

    return (
        <div>
            {/* HERO: the page's single dark focal block (.card-deep, steel → lavender).
                The blurred circle is a decorative "light source" for depth. */}
            <section className="card card-deep relative mb-10 p-8 sm:p-10">
                <div
                    aria-hidden
                    className="pointer-events-none absolute -right-16 -top-20 h-64 w-64 rounded-full bg-lavender-400/40 blur-3xl"
                />

                <p className="eyebrow text-lavender-200">Community fundraising</p>
                <h1 className="h-page mt-2 text-white sm:text-4xl">Active Fundraisers</h1>
                <p className="mt-2 max-w-lg text-sm text-white/75">
                    Support community projects or start your own campaign.
                </p>

                <div className="mt-6 flex flex-wrap items-center gap-3">
                    {/* Small frosted stat pills */}
                    <span className="chip chip-on-dark px-4 py-1.5 text-sm">
                        {campaigns?.length ?? 0} campaigns
                    </span>
                    <span className="chip chip-on-dark px-4 py-1.5 text-sm">
                        ${totalRaised.toLocaleString()} raised
                    </span>
                    <Link to="/campaigns/new" className="btn btn-accent ml-auto">
                        + Start a campaign
                    </Link>
                </div>
            </section>

            <h2 className="eyebrow mb-4">
                Browse campaigns
            </h2>

            {!campaigns || campaigns.length === 0 ? (
                // "Empty state" card, like the one in the design: centred icon + muted text + CTA
                <div className="card mx-auto max-w-md p-12 text-center">
                    <div className="mx-auto grid h-14 w-14 place-items-center rounded-full bg-white/60 text-2xl shadow-glass-sm">
                        🌱
                    </div>
                    <p className="mt-4 font-semibold text-ink">Empty here, for now</p>
                    <p className="mt-1 text-sm text-ink-muted">No campaigns have been created yet.</p>
                    <Link to="/campaigns/new" className="btn btn-primary mt-6">
                        Create the first campaign
                    </Link>
                </div>
            ) : (
                <div className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
                    {campaigns.map((campaign) => (
                        <CampaignCard key={campaign.id} campaign={campaign} />
                    ))}
                </div>
            )}
        </div>
    );
}


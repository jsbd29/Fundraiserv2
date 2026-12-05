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
            <div className="py-12 text-center text-sm text-slate-500">
                Loading campaigns...
            </div>
        );
    }

    if (isError) {
        return (
            <div className="rounded-xl bg-red-50 p-4 text-sm text-red-700">
                Failed to load campaigns: {(error as Error).message}
            </div>
        );
    }

    return (
        <div>
            <div className="mb-8 flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight text-slate-900">
                        Active Fundraisers
                    </h1>
                    <p className="mt-1 text-sm text-slate-600">
                        Support community projects or start your own campaign.
                    </p>
                </div>
            </div>

            {!campaigns || campaigns.length === 0 ? (
                <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
                    <p className="text-slate-600">No campaigns have been created yet.</p>
                    <Link
                        to="/campaigns/new"
                        className="mt-4 inline-block rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
                    >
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


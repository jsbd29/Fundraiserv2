import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { CampaignResponse } from '../types/api';

interface CampaignCardProps {
    campaign: CampaignResponse;
}

export function CampaignCard({ campaign }: CampaignCardProps) {
    const progress = Math.min(
        Math.round((campaign.currentAmount / campaign.goalAmount) * 100),
        100
    );

    // Date.now() is "impure" (different every call), so React's lint rule forbids calling it
    // directly during render. A lazy useState initializer runs it once, when the card mounts.
    const [now] = useState(() => Date.now());
    const daysLeft = Math.max(
        0,
        Math.ceil((new Date(campaign.deadline).getTime() - now) / (1000 * 60 * 60 * 24))
    );

    return (
        <Link
            to={`/campaigns/${campaign.id}`}
            className="flex flex-col justify-between rounded-2xl border border-slate-200 bg-white p-6 shadow-sm transition hover:-translate-y-0.5 hover:shadow-md"
        >
            <div>
                <div className="flex items-center justify-between text-xs text-slate-500">
                    <span>by @{campaign.ownerNickname}</span>
                    <span>{daysLeft === 0 ? 'Ended' : `${daysLeft}d left`}</span>
                </div>

                <h2 className="mt-2 line-clamp-1 text-lg font-bold text-slate-900">
                    {campaign.title}
                </h2>
                <p className="mt-2 line-clamp-2 text-sm text-slate-600">
                    {campaign.description}
                </p>
            </div>

            <div className="mt-6">
                <div className="h-2 w-full overflow-hidden rounded-full bg-slate-100">
                    <div
                        className="h-full rounded-full bg-emerald-500 transition-all"
                        style={{ width: `${progress}%` }}
                    />
                </div>

                <div className="mt-3 flex items-baseline justify-between">
                    <div>
                        <span className="text-base font-bold text-slate-900">
                            ${campaign.currentAmount.toLocaleString()}
                        </span>
                        <span className="ml-1 text-xs text-slate-500">
                            raised of ${campaign.goalAmount.toLocaleString()}
                        </span>
                    </div>
                    <span className="text-xs font-semibold text-emerald-600">{progress}%</span>
                </div>
            </div>
        </Link>
    );
}


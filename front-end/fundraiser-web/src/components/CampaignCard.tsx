import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { CampaignResponse } from '../types/api';
import { ProgressBar } from './ProgressBar';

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
        // Every card uses the same neutral glass (.card) so the grid reads as one calm set;
        // colour only appears in small, meaningful places (chips + progress bar).
        // .card-hover = lift + deeper shadow on hover.
        <Link to={`/campaigns/${campaign.id}`} className="card card-hover flex flex-col justify-between">
            <div>
                <div className="flex items-center justify-between text-xs text-ink-muted">
                    <span>by @{campaign.ownerNickname}</span>
                    {/* Lavender (info) chip while running, peach (warm) chip once ended */}
                    {daysLeft === 0 ? (
                        <span className="chip chip-warm">Ended</span>
                    ) : (
                        <span className="chip chip-accent">{daysLeft}d left</span>
                    )}
                </div>

                <h2 className="h-section mt-3 line-clamp-1">{campaign.title}</h2>
                <p className="mt-2 line-clamp-2 text-sm text-ink-muted">{campaign.description}</p>
            </div>

            <div className="mt-6">
                <ProgressBar percent={progress} />

                <div className="mt-3 flex items-baseline justify-between">
                    <div>
                        <span className="text-base font-bold text-ink">
                            ${campaign.currentAmount.toLocaleString()}
                        </span>
                        <span className="ml-1 text-xs text-ink-muted">
                            raised of ${campaign.goalAmount.toLocaleString()}
                        </span>
                    </div>
                    <span className="chip chip-brand">{progress}%</span>
                </div>
            </div>
        </Link>
    );
}

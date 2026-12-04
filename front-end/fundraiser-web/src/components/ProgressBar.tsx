interface ProgressBarProps {
    /** 0–100. Values outside that range are clamped so the bar never overflows. */
    percent: number;
}

// Shared "raised vs goal" bar, used by CampaignCard (list) and CampaignPage (detail).
// It used to be copy-pasted in both places; one component keeps them identical.
// The look (pressed-in track + sage gradient fill) lives in index.css (.progress-*).
export function ProgressBar({ percent }: ProgressBarProps) {
    const clamped = Math.max(0, Math.min(percent, 100));

    return (
        // role="progressbar" + aria-* lets screen readers announce "42 percent".
        <div
            className="progress-track"
            role="progressbar"
            aria-valuenow={clamped}
            aria-valuemin={0}
            aria-valuemax={100}
        >
            <div className="progress-fill" style={{ width: `${clamped}%` }} />
        </div>
    );
}

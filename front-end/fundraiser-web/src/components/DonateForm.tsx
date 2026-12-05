import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../api/client';
import { useAuth } from '../context/useAuth';

interface DonateFormProps {
    campaignId: string;
}

// Donation form shown in the campaign sidebar.
// - Logged-in users: the server takes their nickname from the JWT, so no name field.
// - Guests: may type a display name (optional, falls back to "Anonymous" server-side).
export function DonateForm({ campaignId }: DonateFormProps) {
    const { isAuthenticated, user } = useAuth();
    const queryClient = useQueryClient();

    const [amount, setAmount] = useState('25');
    const [donorName, setDonorName] = useState('');
    const [message, setMessage] = useState('');
    const [error, setError] = useState<string | null>(null);
    const [success, setSuccess] = useState(false);

    const donateMutation = useMutation({
        mutationFn: () =>
            api.createDonation(campaignId, {
                amount: Number(amount),
                donorName: isAuthenticated ? null : donorName.trim() || null,
                message: message.trim() || null,
            }),
        onSuccess: () => {
            setError(null);
            setSuccess(true);
            setAmount('25');
            setMessage('');
            // Refetch everything that shows the raised amount or the donor list.
            queryClient.invalidateQueries({ queryKey: ['campaign', campaignId] });
            queryClient.invalidateQueries({ queryKey: ['donations', campaignId] });
            queryClient.invalidateQueries({ queryKey: ['campaigns'] });
        },
        onError: (err) => {
            setSuccess(false);
            setError(err instanceof ApiError ? err.message : 'Donation failed.');
        },
    });

    const handleSubmit = (e: React.SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();
        setError(null);
        setSuccess(false);
        donateMutation.mutate();
    };

    // .input (index.css) = recessed glass pill with a lavender glow on focus.
    const inputClass = 'input';

    // One-click amounts shown as glass chips above the amount field.
    const QUICK_AMOUNTS = [10, 25, 50, 100];

    return (
        <form onSubmit={handleSubmit} className="space-y-3">
            <h3 className="h-section">Make a donation</h3>

            {success && (
                <div className="alert-success">
                    Thank you for your donation! 🎉
                </div>
            )}
            {error && <div className="alert-error">{error}</div>}

            <div>
                <label className="label">Amount ($)</label>
                {/* Quick-amount chips: clicking one just fills the input below.
                    The chip matching the current amount is highlighted in sage. */}
                <div className="mb-2 grid grid-cols-4 gap-2">
                    {QUICK_AMOUNTS.map((v) => (
                        <button
                            key={v}
                            type="button"
                            onClick={() => setAmount(String(v))}
                            className={`btn btn-sm px-0 ${Number(amount) === v ? 'btn-primary' : 'btn-secondary'}`}
                        >
                            ${v}
                        </button>
                    ))}
                </div>
                {/* Same limits as CreateDonationRequest.cs: Range(1, 1000000) */}
                <input
                    type="number"
                    required
                    min={1}
                    max={1000000}
                    step="0.01"
                    value={amount}
                    onChange={(e) => setAmount(e.target.value)}
                    className={inputClass}
                />
            </div>

            {isAuthenticated ? (
                <p className="text-xs text-ink-muted">
                    Donating as <strong>@{user?.nickname}</strong>
                </p>
            ) : (
                <div>
                    <label className="label">Your name (optional)</label>
                    <input
                        type="text"
                        maxLength={50}
                        placeholder="Anonymous"
                        value={donorName}
                        onChange={(e) => setDonorName(e.target.value)}
                        className={inputClass}
                    />
                </div>
            )}

            <div>
                <label className="label">Message (optional)</label>
                <textarea
                    rows={2}
                    maxLength={500}
                    value={message}
                    onChange={(e) => setMessage(e.target.value)}
                    className={inputClass}
                />
            </div>

            <button
                type="submit"
                disabled={donateMutation.isPending}
                className="btn btn-primary w-full"
            >
                {donateMutation.isPending ? 'Processing...' : 'Donate'}
            </button>
        </form>
    );
}

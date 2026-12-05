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

    const inputClass = 'mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm';

    return (
        <form onSubmit={handleSubmit} className="space-y-3">
            <h3 className="text-base font-bold text-slate-900">Make a donation</h3>

            {success && (
                <div className="rounded-lg bg-emerald-50 p-3 text-sm font-medium text-emerald-700">
                    Thank you for your donation! 🎉
                </div>
            )}
            {error && <div className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</div>}

            <div>
                <label className="block text-sm font-medium text-slate-700">Amount ($)</label>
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
                <p className="text-xs text-slate-500">
                    Donating as <strong>@{user?.nickname}</strong>
                </p>
            ) : (
                <div>
                    <label className="block text-sm font-medium text-slate-700">Your name (optional)</label>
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
                <label className="block text-sm font-medium text-slate-700">Message (optional)</label>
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
                className="w-full rounded-lg bg-emerald-600 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
            >
                {donateMutation.isPending ? 'Processing...' : 'Donate'}
            </button>
        </form>
    );
}

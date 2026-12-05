import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../api/client';
import { MAX_GOAL } from '../types/api';

export function CreateCampaignPage() {
    const [title, setTitle] = useState('');
    const [description, setDescription] = useState('');
    const [goalAmount, setGoalAmount] = useState('');
    const [deadline, setDeadline] = useState('');
    const [error, setError] = useState<string | null>(null);

    const navigate = useNavigate();
    const queryClient = useQueryClient();

    const createMutation = useMutation({
        mutationFn: api.createCampaign,
        onSuccess: (created) => {
            queryClient.invalidateQueries({ queryKey: ['campaigns'] });
            navigate(`/campaigns/${created.id}`);
        },
        onError: (err) => {
            setError(err instanceof ApiError ? err.message : 'Failed to create campaign.');
        },
    });

    const handleSubmit = (e: React.SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();
        setError(null);

        const parsedGoal = Number(goalAmount);
        if (Number.isNaN(parsedGoal) || parsedGoal < 1 || parsedGoal > MAX_GOAL) {
            setError(`Goal amount must be between $1 and $${MAX_GOAL.toLocaleString()}.`);
            return;
        }

        // Set end-of-day UTC for the selected calendar date
        const isoDeadline = new Date(`${deadline}T23:59:59Z`).toISOString();

        createMutation.mutate({
            title,
            description,
            goalAmount: parsedGoal,
            deadline: isoDeadline,
        });
    };

    // Minimum selectable date: tomorrow, in the user's LOCAL calendar.
    // (toISOString() would give the UTC date, which is off by a day for users far from UTC
    // late in the evening / early in the morning.)
    const t = new Date();
    t.setDate(t.getDate() + 1);
    const tomorrow = `${t.getFullYear()}-${String(t.getMonth() + 1).padStart(2, '0')}-${String(t.getDate()).padStart(2, '0')}`;

    return (
        <div className="mx-auto max-w-xl rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
            <h1 className="text-2xl font-bold text-slate-900">Start a New Campaign</h1>
            <p className="mt-1 text-sm text-slate-500">
                Share your story, set a funding goal, and choose a deadline.
            </p>

            {error && (
                <div className="mt-4 rounded-lg bg-red-50 p-3 text-sm font-medium text-red-700">
                    {error}
                </div>
            )}

            <form onSubmit={handleSubmit} className="mt-6 space-y-5">
                <div>
                    <label className="block text-sm font-medium text-slate-700">
                        Campaign Title
                    </label>
                    <input
                        type="text"
                        required
                        minLength={5}
                        maxLength={120}
                        value={title}
                        onChange={(e) => setTitle(e.target.value)}
                        placeholder="Community Robotics Lab Equipment"
                        className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                    />
                </div>

                <div>
                    <label className="block text-sm font-medium text-slate-700">
                        Description
                    </label>
                    <textarea
                        required
                        rows={4}
                        minLength={20}
                        maxLength={2000}
                        value={description}
                        onChange={(e) => setDescription(e.target.value)}
                        placeholder="Explain what you are raising funds for and how contributions will be used (minimum 20 characters)..."
                        className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                    />
                </div>

                <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                        <label className="block text-sm font-medium text-slate-700">
                            Goal Amount ($)
                        </label>
                        <input
                            type="number"
                            required
                            min={1}
                            max={MAX_GOAL}
                            step="0.01"
                            value={goalAmount}
                            onChange={(e) => setGoalAmount(e.target.value)}
                            placeholder="2500"
                            className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                        />
                    </div>

                    <div>
                        <label className="block text-sm font-medium text-slate-700">
                            Deadline
                        </label>
                        <input
                            type="date"
                            required
                            min={tomorrow}
                            value={deadline}
                            onChange={(e) => setDeadline(e.target.value)}
                            className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                        />
                    </div>
                </div>

                <button
                    type="submit"
                    disabled={createMutation.isPending}
                    className="w-full rounded-lg bg-emerald-600 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                >
                    {createMutation.isPending ? 'Publishing...' : 'Publish Campaign'}
                </button>
            </form>
        </div>
    );
}

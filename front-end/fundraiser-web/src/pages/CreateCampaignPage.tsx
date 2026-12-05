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
        <div className="card mx-auto mt-6 max-w-xl p-5 sm:p-8">
            <p className="eyebrow">New campaign</p>
            <h1 className="h-page mt-1">Start a New Campaign</h1>
            <p className="mt-1 text-sm text-ink-muted">
                Share your story, set a funding goal, and choose a deadline.
            </p>

            {error && (
                <div className="alert-error mt-4">
                    {error}
                </div>
            )}

            <form onSubmit={handleSubmit} className="mt-6 space-y-5">
                <div>
                    <label className="label">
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
                        className="input"
                    />
                </div>

                <div>
                    <label className="label">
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
                        className="input"
                    />
                </div>

                <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                        <label className="label">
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
                            className="input"
                        />
                    </div>

                    <div>
                        <label className="label">
                            Deadline
                        </label>
                        <input
                            type="date"
                            required
                            min={tomorrow}
                            value={deadline}
                            onChange={(e) => setDeadline(e.target.value)}
                            className="input"
                        />
                    </div>
                </div>

                <button
                    type="submit"
                    disabled={createMutation.isPending}
                    className="btn btn-primary w-full"
                >
                    {createMutation.isPending ? 'Publishing...' : 'Publish Campaign'}
                </button>
            </form>
        </div>
    );
}

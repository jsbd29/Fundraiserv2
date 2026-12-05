import { useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../api/client';
import { useAuth } from '../context/useAuth';
import { DonateForm } from '../components/DonateForm';
import { MAX_GOAL } from '../types/api';
import { ProgressBar } from '../components/ProgressBar';

export function CampaignPage() {
    const { id } = useParams<{ id: string }>();
    const { user } = useAuth();
    const navigate = useNavigate();
    const queryClient = useQueryClient();

    // Owner Edit mode state
    const [isEditing, setIsEditing] = useState(false);
    const [editTitle, setEditTitle] = useState('');
    const [editDescription, setEditDescription] = useState('');
    const [editGoal, setEditGoal] = useState('');
    const [editDeadline, setEditDeadline] = useState('');
    const [editError, setEditError] = useState<string | null>(null);

    // Owner Delete state: warning = the 409 "has donations" banner; error = anything else
    const [deleteWarning, setDeleteWarning] = useState<string | null>(null);
    const [deleteError, setDeleteError] = useState<string | null>(null);

    const {
        data: campaign,
        isLoading,
        isError,
    } = useQuery({
        queryKey: ['campaign', id],
        queryFn: () => api.getCampaignById(id!),
        enabled: !!id,
    });

    const { data: donations } = useQuery({
        queryKey: ['donations', id],
        queryFn: () => api.getCampaignDonations(id!),
        enabled: !!id,
    });

    const updateMutation = useMutation({
        mutationFn: () =>
            api.updateCampaign(id!, {
                title: editTitle,
                description: editDescription,
                goalAmount: Number(editGoal),
                // If the date wasn't changed, send the ORIGINAL timestamp back untouched.
                // The server only rejects past deadlines when the deadline changes, so this
                // lets owners edit the text of an ended campaign.
                deadline:
                    campaign && editDeadline === campaign.deadline.split('T')[0]
                        ? campaign.deadline
                        : new Date(`${editDeadline}T23:59:59Z`).toISOString(),
            }),
        onSuccess: () => {
            setIsEditing(false);
            setEditError(null);
            queryClient.invalidateQueries({ queryKey: ['campaign', id] });
            queryClient.invalidateQueries({ queryKey: ['campaigns'] });
        },
        onError: (err) => {
            setEditError(err instanceof ApiError ? err.message : 'Update failed.');
        },
    });

    const deleteMutation = useMutation({
        mutationFn: (confirm: boolean) => api.deleteCampaign(id!, confirm),
        onSuccess: () => {
            queryClient.invalidateQueries({ queryKey: ['campaigns'] });
            navigate('/');
        },
        onError: (err) => {
            // 409 + requiresConfirmation = the campaign has donations. Show a banner asking
            // the owner to confirm, then resend with ?confirm=true.
            if (err instanceof ApiError && err.status === 409 && err.problem?.requiresConfirmation) {
                setDeleteWarning(
                    err.problem.message ||
                    'Warning: This campaign already has donations. Confirm to permanently delete it.'
                );
            } else {
                setDeleteError(err instanceof ApiError ? err.message : 'Failed to delete campaign.');
            }
        },
    });

    if (isLoading) {
        return <div className="py-12 text-center text-sm text-ink-muted">Loading campaign...</div>;
    }

    if (isError || !campaign) {
        return (
            <div className="card mx-auto mt-6 max-w-md text-center">
                <p className="font-medium text-danger">Campaign not found.</p>
                <Link to="/" className="btn btn-secondary btn-sm mt-4">
                    ← Back to all campaigns
                </Link>
            </div>
        );
    }

    const isOwner = user?.id === campaign.ownerId;
    const isEnded = new Date(campaign.deadline) <= new Date();
    const progress = Math.min(
        Math.round((campaign.currentAmount / campaign.goalAmount) * 100),
        100
    );

    const startEditing = () => {
        setEditTitle(campaign.title);
        setEditDescription(campaign.description);
        setEditGoal(String(campaign.goalAmount));
        setEditDeadline(campaign.deadline.split('T')[0]);
        setEditError(null);
        setIsEditing(true);
    };

    const startDelete = () => {
        setDeleteError(null);
        deleteMutation.mutate(false);
    };

    return (
        <div className="mt-6 grid gap-6 lg:grid-cols-3">
            {/* Left Column: Campaign Story & Donor Activity */}
            <div className="space-y-6 lg:col-span-2">
                <div className="card p-8">
                    {isEditing ? (
                        <form
                            onSubmit={(e) => {
                                e.preventDefault();
                                updateMutation.mutate();
                            }}
                            className="space-y-4"
                        >
                            <h2 className="h-section">Edit Campaign</h2>
                            {editError && (
                                <div className="alert-error">{editError}</div>
                            )}
                            <div>
                                <label className="label">Title</label>
                                <input
                                    type="text"
                                    required
                                    minLength={5}
                                    maxLength={120}
                                    value={editTitle}
                                    onChange={(e) => setEditTitle(e.target.value)}
                                    className="input"
                                />
                            </div>
                            <div>
                                <label className="label">Description</label>
                                <textarea
                                    required
                                    rows={4}
                                    minLength={20}
                                    maxLength={2000}
                                    value={editDescription}
                                    onChange={(e) => setEditDescription(e.target.value)}
                                    className="input"
                                />
                            </div>
                            <div className="grid gap-4 sm:grid-cols-2">
                                <div>
                                    <label className="label">Goal ($)</label>
                                    <input
                                        type="number"
                                        required
                                        min={1}
                                        max={MAX_GOAL}
                                        step="0.01"
                                        value={editGoal}
                                        onChange={(e) => setEditGoal(e.target.value)}
                                        className="input"
                                    />
                                </div>
                                <div>
                                    <label className="label">Deadline</label>
                                    <input
                                        type="date"
                                        required
                                        value={editDeadline}
                                        onChange={(e) => setEditDeadline(e.target.value)}
                                        className="input"
                                    />
                                </div>
                            </div>
                            <div className="flex gap-3 pt-2">
                                <button
                                    type="submit"
                                    disabled={updateMutation.isPending}
                                    className="btn btn-primary"
                                >
                                    {updateMutation.isPending ? 'Saving...' : 'Save Changes'}
                                </button>
                                <button
                                    type="button"
                                    onClick={() => setIsEditing(false)}
                                    className="btn btn-secondary"
                                >
                                    Cancel
                                </button>
                            </div>
                        </form>
                    ) : (
                        <>
                            <div className="flex flex-wrap items-center justify-between gap-2">
                                <span className="text-xs font-medium text-ink-muted">
                                    Organized by <strong className="text-ink">@{campaign.ownerNickname}</strong> ·{' '}
                                    {isEnded ? 'Ended' : 'Ends'} {new Date(campaign.deadline).toLocaleDateString()}
                                </span>

                                {isOwner && (
                                    <div className="flex gap-2">
                                        <button
                                            onClick={startEditing}
                                            className="btn btn-secondary btn-sm"
                                        >
                                            Edit
                                        </button>
                                        <button
                                            onClick={startDelete}
                                            disabled={deleteMutation.isPending}
                                            className="btn btn-danger-soft btn-sm"
                                        >
                                            Delete
                                        </button>
                                    </div>
                                )}
                            </div>

                            {deleteError && (
                                <div className="alert-error mt-4">{deleteError}</div>
                            )}

                            {/* Two-step deletion confirmation banner when backend returns 409 Conflict */}
                            {deleteWarning && (
                                <div className="alert-warning mt-4">
                                    <p className="font-semibold">{deleteWarning}</p>
                                    <div className="mt-3 flex gap-3">
                                        <button
                                            onClick={() => deleteMutation.mutate(true)}
                                            disabled={deleteMutation.isPending}
                                            className="btn btn-danger btn-sm"
                                        >
                                            {deleteMutation.isPending ? 'Deleting...' : 'Yes, Permanently Delete'}
                                        </button>
                                        <button
                                            onClick={() => setDeleteWarning(null)}
                                            className="btn btn-secondary btn-sm"
                                        >
                                            Cancel
                                        </button>
                                    </div>
                                </div>
                            )}

                            <h1 className="h-page mt-4">
                                {campaign.title}
                            </h1>
                            {/* whitespace-pre-line keeps the line breaks the owner typed */}
                            <p className="mt-4 whitespace-pre-line text-ink/85">{campaign.description}</p>
                        </>
                    )}
                </div>

                {/* Donor activity */}
                <div className="card p-8">
                    <h2 className="h-section">
                        Donations {donations && donations.length > 0 && `(${donations.length})`}
                    </h2>
                    {!donations || donations.length === 0 ? (
                        <p className="mt-3 text-sm text-ink-muted">No donations yet. Be the first!</p>
                    ) : (
                        <ul className="mt-4 space-y-2">
                            {donations.map((d) => (
                                <li key={d.id} className="rounded-2xl border border-white/60 bg-white/40 px-4 py-3">
                                    <div className="flex items-baseline justify-between">
                                        <span className="text-sm font-semibold text-ink">
                                            {d.donorDisplayName}
                                        </span>
                                        <span className="chip chip-brand">
                                            ${d.amount.toLocaleString()}
                                        </span>
                                    </div>
                                    {d.message && <p className="mt-1 text-sm text-ink-muted">“{d.message}”</p>}
                                    <p className="mt-1 text-xs text-ink-muted/70">
                                        {new Date(d.createdAt).toLocaleString()}
                                    </p>
                                </li>
                            ))}
                        </ul>
                    )}
                </div>
            </div>

            {/* Right Column: Progress + Donate */}
            <aside className="space-y-6 lg:sticky lg:top-28 lg:self-start">
                {/* Stats: this page's single dark focal block (.card-deep), so the raised
                    amount is the first thing you see. */}
                <div className="card card-deep">
                    <p className="eyebrow text-lavender-200">Raised</p>
                    <p className="mt-1 text-4xl font-semibold tracking-tight">
                        ${campaign.currentAmount.toLocaleString()}
                    </p>
                    <p className="text-sm text-white/70">
                        raised of ${campaign.goalAmount.toLocaleString()} goal
                    </p>
                    <div className="mt-4">
                        <ProgressBar percent={progress} />
                    </div>
                    <p className="mt-2 text-xs font-semibold text-lavender-200">{progress}% funded</p>
                </div>

                <div className="card">
                    {isEnded ? (
                        <p className="text-sm font-medium text-ink-muted">
                            This campaign has ended and is no longer accepting donations.
                        </p>
                    ) : (
                        <DonateForm campaignId={campaign.id} />
                    )}
                </div>
            </aside>
        </div>
    );
}

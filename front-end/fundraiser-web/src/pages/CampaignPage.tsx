import { useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../api/client';
import { useAuth } from '../context/useAuth';
import { DonateForm } from '../components/DonateForm';
import { MAX_GOAL } from '../types/api';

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
        return <div className="py-12 text-center text-sm text-slate-500">Loading campaign...</div>;
    }

    if (isError || !campaign) {
        return (
            <div className="rounded-xl bg-red-50 p-6 text-center">
                <p className="font-medium text-red-700">Campaign not found.</p>
                <Link to="/" className="mt-3 inline-block text-sm text-emerald-600 hover:underline">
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
        <div className="grid gap-8 lg:grid-cols-3">
            {/* Left Column: Campaign Story & Donor Activity */}
            <div className="space-y-6 lg:col-span-2">
                <div className="rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
                    {isEditing ? (
                        <form
                            onSubmit={(e) => {
                                e.preventDefault();
                                updateMutation.mutate();
                            }}
                            className="space-y-4"
                        >
                            <h2 className="text-xl font-bold text-slate-900">Edit Campaign</h2>
                            {editError && (
                                <div className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{editError}</div>
                            )}
                            <div>
                                <label className="block text-sm font-medium text-slate-700">Title</label>
                                <input
                                    type="text"
                                    required
                                    minLength={5}
                                    maxLength={120}
                                    value={editTitle}
                                    onChange={(e) => setEditTitle(e.target.value)}
                                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                                />
                            </div>
                            <div>
                                <label className="block text-sm font-medium text-slate-700">Description</label>
                                <textarea
                                    required
                                    rows={4}
                                    minLength={20}
                                    maxLength={2000}
                                    value={editDescription}
                                    onChange={(e) => setEditDescription(e.target.value)}
                                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                                />
                            </div>
                            <div className="grid gap-4 sm:grid-cols-2">
                                <div>
                                    <label className="block text-sm font-medium text-slate-700">Goal ($)</label>
                                    <input
                                        type="number"
                                        required
                                        min={1}
                                        max={MAX_GOAL}
                                        step="0.01"
                                        value={editGoal}
                                        onChange={(e) => setEditGoal(e.target.value)}
                                        className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                                    />
                                </div>
                                <div>
                                    <label className="block text-sm font-medium text-slate-700">Deadline</label>
                                    <input
                                        type="date"
                                        required
                                        value={editDeadline}
                                        onChange={(e) => setEditDeadline(e.target.value)}
                                        className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                                    />
                                </div>
                            </div>
                            <div className="flex gap-3 pt-2">
                                <button
                                    type="submit"
                                    disabled={updateMutation.isPending}
                                    className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                                >
                                    {updateMutation.isPending ? 'Saving...' : 'Save Changes'}
                                </button>
                                <button
                                    type="button"
                                    onClick={() => setIsEditing(false)}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                                >
                                    Cancel
                                </button>
                            </div>
                        </form>
                    ) : (
                        <>
                            <div className="flex flex-wrap items-center justify-between gap-2">
                                <span className="text-xs font-medium text-slate-500">
                                    Organized by <strong className="text-slate-700">@{campaign.ownerNickname}</strong> ·{' '}
                                    {isEnded ? 'Ended' : 'Ends'} {new Date(campaign.deadline).toLocaleDateString()}
                                </span>

                                {isOwner && (
                                    <div className="flex gap-2">
                                        <button
                                            onClick={startEditing}
                                            className="rounded-lg border border-slate-300 px-3 py-1 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                                        >
                                            Edit
                                        </button>
                                        <button
                                            onClick={startDelete}
                                            disabled={deleteMutation.isPending}
                                            className="rounded-lg border border-red-200 bg-red-50 px-3 py-1 text-xs font-semibold text-red-700 hover:bg-red-100"
                                        >
                                            Delete
                                        </button>
                                    </div>
                                )}
                            </div>

                            {deleteError && (
                                <div className="mt-4 rounded-lg bg-red-50 p-3 text-sm text-red-700">{deleteError}</div>
                            )}

                            {/* Two-step deletion confirmation banner when backend returns 409 Conflict */}
                            {deleteWarning && (
                                <div className="mt-4 rounded-xl border border-amber-300 bg-amber-50 p-4">
                                    <p className="text-sm font-semibold text-amber-900">{deleteWarning}</p>
                                    <div className="mt-3 flex gap-3">
                                        <button
                                            onClick={() => deleteMutation.mutate(true)}
                                            disabled={deleteMutation.isPending}
                                            className="rounded-lg bg-red-600 px-3.5 py-1.5 text-xs font-semibold text-white hover:bg-red-700"
                                        >
                                            {deleteMutation.isPending ? 'Deleting...' : 'Yes, Permanently Delete'}
                                        </button>
                                        <button
                                            onClick={() => setDeleteWarning(null)}
                                            className="rounded-lg border border-slate-300 bg-white px-3.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                                        >
                                            Cancel
                                        </button>
                                    </div>
                                </div>
                            )}

                            <h1 className="mt-4 text-3xl font-bold tracking-tight text-slate-900">
                                {campaign.title}
                            </h1>
                            {/* whitespace-pre-line keeps the line breaks the owner typed */}
                            <p className="mt-4 whitespace-pre-line text-slate-700">{campaign.description}</p>
                        </>
                    )}
                </div>

                {/* Donor activity */}
                <div className="rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
                    <h2 className="text-lg font-bold text-slate-900">
                        Donations {donations && donations.length > 0 && `(${donations.length})`}
                    </h2>
                    {!donations || donations.length === 0 ? (
                        <p className="mt-3 text-sm text-slate-500">No donations yet. Be the first!</p>
                    ) : (
                        <ul className="mt-4 divide-y divide-slate-100">
                            {donations.map((d) => (
                                <li key={d.id} className="py-3">
                                    <div className="flex items-baseline justify-between">
                                        <span className="text-sm font-semibold text-slate-800">
                                            {d.donorDisplayName}
                                        </span>
                                        <span className="text-sm font-bold text-emerald-600">
                                            ${d.amount.toLocaleString()}
                                        </span>
                                    </div>
                                    {d.message && <p className="mt-1 text-sm text-slate-600">“{d.message}”</p>}
                                    <p className="mt-1 text-xs text-slate-400">
                                        {new Date(d.createdAt).toLocaleString()}
                                    </p>
                                </li>
                            ))}
                        </ul>
                    )}
                </div>
            </div>

            {/* Right Column: Progress + Donate */}
            <aside className="space-y-6">
                <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
                    <p className="text-2xl font-bold text-slate-900">
                        ${campaign.currentAmount.toLocaleString()}
                    </p>
                    <p className="text-sm text-slate-500">
                        raised of ${campaign.goalAmount.toLocaleString()} goal
                    </p>
                    <div className="mt-4 h-2.5 w-full overflow-hidden rounded-full bg-slate-100">
                        <div
                            className="h-full rounded-full bg-emerald-500 transition-all"
                            style={{ width: `${progress}%` }}
                        />
                    </div>
                    <p className="mt-2 text-xs font-semibold text-emerald-600">{progress}% funded</p>
                </div>

                <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
                    {isEnded ? (
                        <p className="text-sm font-medium text-slate-600">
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

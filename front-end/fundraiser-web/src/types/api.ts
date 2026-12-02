// Auth & Users
export interface UserResponse {
    id: string;
    email: string;
    nickname: string;
    createdAt: string;
}

export interface AuthResponse {
    token: string;
    user: UserResponse;
}

export interface RegisterRequest {
    email: string;
    nickname: string;
    password: string;
}

export interface LoginRequest {
    identifier: string; // email or nickname
    password: string;
}

// Campaigns
// Must match back-end/DTOs/CampaignLimits.cs (MaxGoal).
export const MAX_GOAL = 10_000_000;

export interface CampaignResponse {
    id: string;
    title: string;
    description: string;
    goalAmount: number;
    currentAmount: number;
    deadline: string;
    createdAt: string;
    ownerId: string;
    ownerNickname: string;
}

export interface CreateCampaignRequest {
    title: string;
    description: string;
    goalAmount: number;
    deadline: string;
}

export type UpdateCampaignRequest = CreateCampaignRequest;

// Donations
export interface DonationResponse {
    id: string;
    campaignId: string;
    amount: number;
    donorDisplayName: string;
    message: string | null;
    createdAt: string;
    updatedCampaignAmount: number;
}

export interface CreateDonationRequest {
    amount: number;
    donorName?: string | null;
    message?: string | null;
}

// ASP.NET Core ProblemDetails & Validation Error Shape
export interface ApiProblemDetails {
    title?: string;
    detail?: string;
    message?: string;
    status?: number;
    requiresConfirmation?: boolean;
    errors?: Record<string, string[]>;
}

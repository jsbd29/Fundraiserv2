import type {
    ApiProblemDetails,
    AuthResponse,
    CampaignResponse,
    CreateCampaignRequest,
    CreateDonationRequest,
    DonationResponse,
    LoginRequest,
    RegisterRequest,
    UpdateCampaignRequest,
} from '../types/api';

const BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5156';
export const TOKEN_STORAGE_KEY = 'fundraiser_token';

// Fired when the server rejects our token (expired/invalid). AuthContext listens for it
// and logs the user out, so the UI never shows "logged in" with a dead token.
export const UNAUTHORIZED_EVENT = 'auth:unauthorized';

export class ApiError extends Error {
    status: number;
    problem?: ApiProblemDetails;

    constructor(status: number, message: string, problem?: ApiProblemDetails) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.problem = problem;
    }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
    const token = localStorage.getItem(TOKEN_STORAGE_KEY);

    const headers = new Headers(options.headers);
    if (options.body && !headers.has('Content-Type')) {
        headers.set('Content-Type', 'application/json');
    }
    if (token) {
        headers.set('Authorization', `Bearer ${token}`);
    }

    const response = await fetch(`${BASE_URL}${path}`, {
        ...options,
        headers,
    });

    if (!response.ok) {
        // Only when we SENT a token: a 401 from /login (wrong password) must not log anyone out.
        if (response.status === 401 && token) {
            window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
        }

        let problem: ApiProblemDetails | undefined;
        try {
            problem = (await response.json()) as ApiProblemDetails;
        } catch {
            // Response had no JSON body
        }

        // Extract first validation error or fallback to message/detail/title
        const firstValidationError = problem?.errors
            ? Object.values(problem.errors).flat()[0]
            : undefined;

        const message =
            firstValidationError ||
            problem?.message ||
            problem?.detail ||
            problem?.title ||
            `Request failed with status ${response.status}`;

        throw new ApiError(response.status, message, problem);
    }

    // Handle 204 No Content (e.g., DELETE /api/campaigns/{id})
    if (response.status === 204) {
        return undefined as T;
    }

    return (await response.json()) as T;
}

export const api = {
    // Users & Auth
    register: (data: RegisterRequest) =>
        request<AuthResponse>('/api/users/register', {
            method: 'POST',
            body: JSON.stringify(data),
        }),

    login: (data: LoginRequest) =>
        request<AuthResponse>('/api/users/login', {
            method: 'POST',
            body: JSON.stringify(data),
        }),

    // Campaigns
    getCampaigns: () => request<CampaignResponse[]>('/api/campaigns'),

    getCampaignById: (id: string) =>
        request<CampaignResponse>(`/api/campaigns/${id}`),

    createCampaign: (data: CreateCampaignRequest) =>
        request<CampaignResponse>('/api/campaigns', {
            method: 'POST',
            body: JSON.stringify(data),
        }),

    updateCampaign: (id: string, data: UpdateCampaignRequest) =>
        request<CampaignResponse>(`/api/campaigns/${id}`, {
            method: 'PUT',
            body: JSON.stringify(data),
        }),

    deleteCampaign: (id: string, confirm = false) =>
        request<void>(`/api/campaigns/${id}?confirm=${confirm}`, {
            method: 'DELETE',
        }),

    // Donations
    getCampaignDonations: (campaignId: string) =>
        request<DonationResponse[]>(`/api/campaigns/${campaignId}/donations`),

    createDonation: (campaignId: string, data: CreateDonationRequest) =>
        request<DonationResponse>(`/api/campaigns/${campaignId}/donations`, {
            method: 'POST',
            body: JSON.stringify(data),
        }),
};

export interface ShortLink {
    id: string;
    originalUrl: string;
    shortCode: string;
    shortUrl: string;
    createdAt: string;
    expiresAt: string | null;
    isActive: boolean;
}

export interface CreateLinkRequest {
    originalUrl: string;
}
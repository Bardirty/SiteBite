import type { ShortLink, CreateLinkRequest } from "../types/link";

const API_URL = "/api/Links";

export const linksApi = {
    async getAll(): Promise<ShortLink[]> {
        const response = await fetch(API_URL);

        if (!response.ok) {
            throw new Error("Failed to fetch links");
        }

        return response.json();
    },

    async create(request: CreateLinkRequest): Promise<ShortLink> {
        const response = await fetch(API_URL, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
            },
            body: JSON.stringify(request),
        });

        if (!response.ok) {
            throw new Error("Failed to create link");
        }

        return response.json();
    },

    async delete(id: string): Promise<void> {
        const response = await fetch(`${API_URL}/${id}`, {
            method: 'DELETE',
        });

        if (!response.ok) {
            throw new Error('Failed to delete link');
        }
    },
};
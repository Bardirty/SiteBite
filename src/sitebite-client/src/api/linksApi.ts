import type { ShortLink, CreateLinkRequest } from "../types/link";

const API_URL = "/api/Links";
const ANALYTICS_URL = "/api/analytics";

export interface LinkStats {
    linkId: string;
    totalClicks: number;
    clicksToday: number;
    clicksLast7Days: number;
    clicksLast30Days: number;
}

export interface DailyClickStats {
    date: string;
    clicks: number;
}

export const linksApi = {
    async getAll(): Promise<ShortLink[]> {
        const response = await fetch(API_URL, {
            credentials: "same-origin",
        });

        if (!response.ok) {
            throw new Error("Failed to fetch links");
        }

        return response.json();
    },

    async create(request: CreateLinkRequest): Promise<ShortLink> {
        const response = await fetch(API_URL, {
            method: "POST",
            credentials: "same-origin",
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

    async update(id: string, originalUrl: string): Promise<void> {
        const response = await fetch(`${API_URL}/${id}`, {
            method: "PUT",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json",
            },
            body: JSON.stringify({ originalUrl }),
        });

        if (!response.ok) {
            throw new Error("Failed to update link");
        }
    },

    async delete(id: string): Promise<void> {
        const response = await fetch(`${API_URL}/${id}`, {
            method: "DELETE",
            credentials: "same-origin",
        });

        if (!response.ok) {
            throw new Error("Failed to delete link");
        }
    },

    async getStats(linkId: string): Promise<LinkStats> {
        const response = await fetch(
            `${ANALYTICS_URL}/links/${linkId}/stats`,
            {
                credentials: "same-origin",
            }
        );

        if (!response.ok) {
            throw new Error("Failed to fetch link analytics");
        }

        return response.json();
    },

    async getDailyStats(linkId: string): Promise<DailyClickStats[]> {
        const response = await fetch(
            `${ANALYTICS_URL}/links/${linkId}/stats/daily`,
            {
                credentials: "same-origin",
            }
        );

        if (!response.ok) {
            throw new Error("Failed to fetch daily analytics");
        }

        return response.json();
    },
};
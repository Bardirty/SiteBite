const API_URL = '/api/Session';

export const sessionApi = {
    async initialize(): Promise<void> {
        const response = await fetch(API_URL, {
            method: 'GET',
            credentials: 'same-origin',
        });

        if (!response.ok) {
            throw new Error('Failed to initialize session.');
        }
    },
};

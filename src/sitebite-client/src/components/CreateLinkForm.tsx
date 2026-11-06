
import { useState } from 'react';
import { linksApi } from '../api/linksApi';
import type { ShortLink } from '../types/link';

interface CreateLinkFormProps {
    onLinkCreated: (link: ShortLink) => void;
}

function CreateLinkForm({ onLinkCreated }: CreateLinkFormProps) {
    const [originalUrl, setOriginalUrl] = useState('');
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const handleSubmit = async (
        event: React.FormEvent<HTMLFormElement>
    ) => {
        event.preventDefault();

        setLoading(true);
        setError(null);

        try {
            const link = await linksApi.create({ originalUrl });
            onLinkCreated(link);
            setOriginalUrl('');
        } catch (err) {
            setError(
                err instanceof Error ? err.message : 'Something went wrong'
            );
        } finally {
            setLoading(false);
        }
    };

    return (
        <form onSubmit={handleSubmit}>
            <input
                type="url"
                placeholder="Enter your long URL..."
                value={originalUrl}
                onChange={(event) => setOriginalUrl(event.target.value)}
                required
            />

            <button type="submit" disabled={loading}>
                {loading ? 'Creating...' : 'Shorten URL'}
            </button>

            {error && <p>{error}</p>}
        </form>
    );
}

export default CreateLinkForm;

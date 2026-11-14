
import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import CreateLinkForm from '../components/CreateLinkForm';
import { linksApi } from '../api/linksApi';
import type { ShortLink } from '../types/link';

function Home() {
    const [links, setLinks] = useState<ShortLink[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    const loadLinks = useCallback(async () => {
        setLoading(true);

        try {
            const data = await linksApi.getAll();
            setLinks(data.slice(0, 3));
            setError(null);
        } catch (err) {
            setError(
                err instanceof Error
                    ? err.message
                    : 'Failed to load links.'
            );
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadLinks();
    }, [loadLinks]);

    const handleLinkCreated = (link: ShortLink) => {
        setLinks(previous => [link, ...previous].slice(0, 3));
    };

    return (
        <>
            <section className="panel home-create">
                <h2>Shorten your URL</h2>
                <p>
                    Transform your long URLs into short,
                    shareable links.
                </p>

                <CreateLinkForm onLinkCreated={handleLinkCreated} />
            </section>

            <section className="panel home-recent">
                <div className="section-header">
                    <h2>Recent Links</h2>
                    <Link to="/links">VIEW ALL →</Link>
                </div>

                {loading && <p>Loading recent links...</p>}

                {error && (
                    <div className="error-state">
                        <p>{error}</p>
                        <button onClick={loadLinks}>RETRY</button>
                    </div>
                )}

                {!loading && !error && links.length === 0 && (
                    <div className="empty-state">
                        <h3>[ NO RECORDS FOUND ]</h3>
                        <p>Your recent links will appear here.</p>
                    </div>
                )}

                {!loading && !error && links.map(link => (
                    <div className="link-entry" key={link.id}>
                        <p className="link-original">
                            Original: {link.originalUrl}
                        </p>

                        <div className="link-actions">
                            <a
                                href={link.shortUrl}
                                target="_blank"
                                rel="noreferrer"
                            >
                                {link.shortUrl}
                            </a>
                        </div>
                    </div>
                ))}
            </section>
        </>
    );
}

export default Home;

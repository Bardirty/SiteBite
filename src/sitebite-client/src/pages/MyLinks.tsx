
import { useCallback, useEffect, useMemo, useState } from 'react';
import { linksApi } from '../api/linksApi';
import type { ShortLink } from '../types/link';

type SortOrder = 'newest' | 'oldest';

function formatDate(date: string) {
    return new Date(date).toLocaleString('pl-PL', {
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        hour12: false,
    });
}

function MyLinks() {
    const [links, setLinks] = useState<ShortLink[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    const [search, setSearch] = useState('');
    const [sortOrder, setSortOrder] = useState<SortOrder>('newest');

    const [editingId, setEditingId] = useState<string | null>(null);
    const [editedUrl, setEditedUrl] = useState('');
    const [saving, setSaving] = useState(false);
    const [editError, setEditError] = useState<string | null>(null);

    const [confirmDeleteId, setConfirmDeleteId] = useState<string | null>(null);
    const [deleting, setDeleting] = useState(false);
    const [deleteError, setDeleteError] = useState<string | null>(null);

    const loadLinks = useCallback(async () => {
        setLoading(true);

        try {
            const data = await linksApi.getAll();
            setLinks(data);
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

    const filteredLinks = useMemo(() => {
        const query = search.toLowerCase().trim();

        return [...links]
            .filter(link =>
                link.originalUrl.toLowerCase().includes(query) ||
                link.shortCode.toLowerCase().includes(query)
            )
            .sort((a, b) => {
                const difference =
                    new Date(a.createdAt).getTime() -
                    new Date(b.createdAt).getTime();

                return sortOrder === 'newest'
                    ? -difference
                    : difference;
            });
    }, [links, search, sortOrder]);

    const handleCopy = async (url: string) => {
        await navigator.clipboard.writeText(url);
    };

    const startEditing = (link: ShortLink) => {
        setEditingId(link.id);
        setEditedUrl(link.originalUrl);
        setEditError(null);
    };

    const cancelEditing = () => {
        setEditingId(null);
        setEditedUrl('');
        setEditError(null);
    };

    const handleUpdate = async (id: string) => {
        if (!editedUrl.trim()) {
            setEditError('URL cannot be empty.');
            return;
        }

        setSaving(true);
        setEditError(null);

        try {
            await linksApi.update(id, editedUrl.trim());

            setLinks(previous =>
                previous.map(link =>
                    link.id === id
                        ? { ...link, originalUrl: editedUrl.trim() }
                        : link
                )
            );

            cancelEditing();
        } catch (err) {
            setEditError(
                err instanceof Error ? err.message : 'Failed to update link.'
            );
        } finally {
            setSaving(false);
        }
    };

    const handleDelete = async (id: string) => {
        setDeleting(true);
        setDeleteError(null);

        try {
            await linksApi.delete(id);

            setLinks(previous =>
                previous.filter(link => link.id !== id)
            );

            setConfirmDeleteId(null);
        } catch (err) {
            setDeleteError(
                err instanceof Error ? err.message : 'Failed to delete link.'
            );
        } finally {
            setDeleting(false);
        }
    };

    return (
        <section className="panel my-links">
            <div className="section-header">
                <h2>My Links</h2>
                <span>{links.length} RECORDS</span>
            </div>

            <div className="links-toolbar">
                <input
                    type="search"
                    placeholder="Search by URL or short code..."
                    value={search}
                    onChange={event => setSearch(event.target.value)}
                />

                <select
                    value={sortOrder}
                    onChange={event =>
                        setSortOrder(event.target.value as SortOrder)
                    }
                >
                    <option value="newest">Newest first</option>
                    <option value="oldest">Oldest first</option>
                </select>
            </div>

            {loading && (
                <div className="loading-state">
                    <div className="loading-spinner" />
                    <span>FETCHING URL RECORDS...</span>
                </div>
            )}

            {error && (
                <div className="error-state">
                    <h3>[ CONNECTION FAILED ]</h3>
                    <p>{error}</p>
                    <button onClick={loadLinks}>RETRY</button>
                </div>
            )}

            {!loading && !error && filteredLinks.length === 0 && (
                <div className="empty-state">
                    <h3>[ NO RECORDS FOUND ]</h3>
                    <p>
                        {search
                            ? 'No links match your search.'
                            : 'Your collection is currently empty.'}
                    </p>
                </div>
            )}

            {!loading && !error && filteredLinks.map((link, index) => {
                const isExpired = link.expiresAt
                    ? new Date(link.expiresAt) <= new Date()
                    : false;

                return (
                    <article className="link-entry" key={link.id}>
                        <div className="link-header">
                            <h3>
                                [ LINK #{String(index + 1).padStart(3, '0')} ]
                            </h3>

                            <span className={
                                isExpired ? 'status-expired' : 'status-active'
                            }>
                                {isExpired ? 'EXPIRED' : 'ACTIVE'}
                            </span>
                        </div>

                        {editingId === link.id ? (
                            <div className="link-edit-form">
                                <label>Original URL</label>

                                <input
                                    type="url"
                                    value={editedUrl}
                                    onChange={event => setEditedUrl(event.target.value)}
                                    disabled={saving}
                                    autoFocus
                                />

                                {editError && (
                                    <p className="error-message">{editError}</p>
                                )}

                                <div className="link-edit-actions">
                                    <button
                                        onClick={() => handleUpdate(link.id)}
                                        disabled={saving}
                                    >
                                        {saving ? 'SAVING...' : 'SAVE'}
                                    </button>

                                    <button
                                        onClick={cancelEditing}
                                        disabled={saving}
                                    >
                                        CANCEL
                                    </button>
                                </div>
                            </div>
                        ) : (
                            <p className="link-original">
                                Original: {link.originalUrl}
                            </p>
                        )}

                        <div className="link-actions">
                            <a
                                href={link.shortUrl}
                                target="_blank"
                                rel="noreferrer"
                            >
                                {link.shortUrl}
                            </a>

                            <button onClick={() => handleCopy(link.shortUrl)}>
                                COPY
                            </button>
                            {editingId !== link.id && (
                                <button onClick={() => startEditing(link)}>
                                    EDIT
                                </button>
                            )}
                            {editingId !== link.id && (
                                <button
                                    onClick={() => {
                                        setConfirmDeleteId(link.id);
                                        setDeleteError(null);
                                    }}
                                >
                                    DELETE
                                </button>
                            )}
                        </div>

                        {confirmDeleteId === link.id && (
                            <div className="delete-confirmation">
                                <p>Are you sure you want to delete this link?</p>

                                {deleteError && (
                                    <p className="error-message">{deleteError}</p>
                                )}

                                <div className="delete-confirmation-actions">
                                    <button
                                        onClick={() => handleDelete(link.id)}
                                        disabled={deleting}
                                    >
                                        {deleting ? 'DELETING...' : 'CONFIRM'}
                                    </button>

                                    <button
                                        onClick={() => setConfirmDeleteId(null)}
                                        disabled={deleting}
                                    >
                                        CANCEL
                                    </button>
                                </div>
                            </div>
                        )}

                        <p className="link-date">
                            Created: {formatDate(link.createdAt)}
                        </p>
                    </article>
                );
            })}
        </section>
    );
}

export default MyLinks;

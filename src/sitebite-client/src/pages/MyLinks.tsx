
import { useCallback, useEffect, useMemo, useState } from 'react';
import { linksApi } from '../api/linksApi';
import type { ShortLink } from '../types/link';
import type { LinkStats, DailyClickStats } from '../api/linksApi';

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

function formatDay(date: string) {
    return new Date(`${date}T00:00:00`).toLocaleDateString('pl-PL', {
        day: '2-digit',
        month: '2-digit',
    });
}

function ClicksChart({ data }: { data: DailyClickStats[] }) {
    const [activePoint, setActivePoint] = useState<number | null>(null);

    if (data.length === 0) {
        return <p>No analytics data available.</p>;
    }

    const width = 700;
    const height = 220;
    const padding = 35;

    const maxClicks = Math.max(
        ...data.map(item => item.clicks),
        1
    );

    const points = data.map((item, index) => {
        const x =
            padding +
            (index / Math.max(data.length - 1, 1)) *
            (width - padding * 2);

        const y =
            height -
            padding -
            (item.clicks / maxClicks) *
            (height - padding * 2);

        return {
            x,
            y,
            clicks: item.clicks,
            date: item.date,
        };
    });

    // Smooth curve using cubic Bezier curves
    const smoothPath = points.reduce((path, point, index) => {
        if (index === 0) {
            return `M ${point.x} ${point.y}`;
        }

        const previous = points[index - 1];
        const midpointX = (previous.x + point.x) / 2;

        return (
            path +
            ` C ${midpointX} ${previous.y},` +
            ` ${midpointX} ${point.y},` +
            ` ${point.x} ${point.y}`
        );
    }, '');

    // Area under the curve
    const areaPath = [
        smoothPath,
        `L ${points[points.length - 1].x} ${height - padding}`,
        `L ${points[0].x} ${height - padding}`,
        'Z',
    ].join(' ');

    const selectedPoint =
        activePoint !== null ? points[activePoint] : null;

    // Keep tooltip inside chart boundaries
    const tooltipWidth = 115;
    const tooltipHeight = 42;

    const tooltipX = selectedPoint
        ? Math.max(
            5,
            Math.min(
                selectedPoint.x - tooltipWidth / 2,
                width - tooltipWidth - 5
            )
        )
        : 0;

    const tooltipY = selectedPoint
        ? Math.max(5, selectedPoint.y - tooltipHeight - 12)
        : 0;

    return (
        <div className="analytics-chart">
            <svg
                viewBox={`0 0 ${width} ${height}`}
                className="analytics-chart-svg"
                preserveAspectRatio="none"
            >
                {/* Grid */}
                {[0, 0.25, 0.5, 0.75, 1].map(value => {
                    const y =
                        height -
                        padding -
                        value * (height - padding * 2);

                    return (
                        <line
                            key={value}
                            x1={padding}
                            y1={y}
                            x2={width - padding}
                            y2={y}
                            className="chart-grid-line"
                        />
                    );
                })}

                {/* Area */}
                <path
                    d={areaPath}
                    className="chart-area"
                />

                {/* Smooth line */}
                <path
                    d={smoothPath}
                    className="chart-line"
                />

                {/* Points */}
                {points.map((point, index) => (
                    <g key={index}>
                        {/* Invisible larger hover area */}
                        <circle
                            cx={point.x}
                            cy={point.y}
                            r="12"
                            fill="transparent"
                            onMouseEnter={() => setActivePoint(index)}
                            onMouseLeave={() => setActivePoint(null)}
                        />

                        {/* Visible point */}
                        <circle
                            cx={point.x}
                            cy={point.y}
                            r={activePoint === index ? 5 : 3}
                            className={`chart-point ${
                                activePoint === index
                                    ? 'chart-point-active'
                                    : ''
                            }`}
                            pointerEvents="none"
                        />
                    </g>
                ))}

                {/* Tooltip */}
                {selectedPoint && (
                    <g className="chart-tooltip">
                        <rect
                            x={tooltipX}
                            y={tooltipY}
                            width={tooltipWidth}
                            height={tooltipHeight}
                            rx="3"
                            className="chart-tooltip-bg"
                        />

                        <text
                            x={tooltipX + tooltipWidth / 2}
                            y={tooltipY + 16}
                            textAnchor="middle"
                            className="chart-tooltip-date"
                        >
                            {formatDay(selectedPoint.date)}
                        </text>

                        <text
                            x={tooltipX + tooltipWidth / 2}
                            y={tooltipY + 32}
                            textAnchor="middle"
                            className="chart-tooltip-value"
                        >
                            {selectedPoint.clicks} clicks
                        </text>
                    </g>
                )}
            </svg>

            <div className="chart-labels">
                <span>{formatDay(data[0].date)}</span>
                <span>
                    {formatDay(data[Math.floor(data.length / 2)].date)}
                </span>
                <span>{formatDay(data[data.length - 1].date)}</span>
            </div>
        </div>
    );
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

    const [analyticsId, setAnalyticsId] = useState<string | null>(null);
    const [analyticsStats, setAnalyticsStats] = useState<LinkStats | null>(null);
    const [dailyStats, setDailyStats] = useState<DailyClickStats[]>([]);
    const [analyticsLoading, setAnalyticsLoading] = useState(false);
    const [analyticsError, setAnalyticsError] = useState<string | null>(null);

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

            if (analyticsId === id) {
                setAnalyticsId(null);
                setAnalyticsStats(null);
                setDailyStats([]);
            }

            setConfirmDeleteId(null);
        } catch (err) {
            setDeleteError(
                err instanceof Error ? err.message : 'Failed to delete link.'
            );
        } finally {
            setDeleting(false);
        }
    };

    const toggleAnalytics = async (linkId: string) => {
        if (analyticsId === linkId) {
            setAnalyticsId(null);
            return;
        }

        setAnalyticsId(linkId);
        setAnalyticsStats(null);
        setDailyStats([]);
        setAnalyticsError(null);
        setAnalyticsLoading(true);

        try {
            const [stats, daily] = await Promise.all([
                linksApi.getStats(linkId),
                linksApi.getDailyStats(linkId),
            ]);

            setAnalyticsStats(stats);
            setDailyStats(daily);
        } catch (err) {
            setAnalyticsError(
                err instanceof Error
                    ? err.message
                    : 'Failed to load analytics.'
            );
        } finally {
            setAnalyticsLoading(false);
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

                            <button
                                onClick={() => toggleAnalytics(link.id)}
                                className="analytics-toggle"
                            >
                                {analyticsId === link.id
                                    ? 'HIDE ANALYTICS'
                                    : 'ANALYTICS'}
                            </button>
                        </div>

                        {analyticsId === link.id && (
                            <div className="analytics-panel">
                                <div className="analytics-header">
                                    <h3>[ LINK ANALYTICS ]</h3>
                                    <span>LAST 30 DAYS</span>
                                </div>

                                {analyticsLoading && (
                                    <div className="loading-state">
                                        <div className="loading-spinner" />
                                        <span>LOADING ANALYTICS...</span>
                                    </div>
                                )}

                                {analyticsError && (
                                    <div className="error-state">
                                        <p>{analyticsError}</p>
                                        <button
                                            onClick={() => toggleAnalytics(link.id)}
                                        >
                                            RETRY
                                        </button>
                                    </div>
                                )}

                                {!analyticsLoading &&
                                    !analyticsError &&
                                    analyticsStats && (
                                        <>
                                            <div className="analytics-metrics">
                                                <div className="analytics-card">
                                                    <span>TOTAL CLICKS</span>
                                                    <strong>
                                                        {analyticsStats.totalClicks}
                                                    </strong>
                                                </div>

                                                <div className="analytics-card">
                                                    <span>TODAY</span>
                                                    <strong>
                                                        {analyticsStats.clicksToday}
                                                    </strong>
                                                </div>

                                                <div className="analytics-card">
                                                    <span>LAST 7 DAYS</span>
                                                    <strong>
                                                        {analyticsStats.clicksLast7Days}
                                                    </strong>
                                                </div>

                                                <div className="analytics-card">
                                                    <span>LAST 30 DAYS</span>
                                                    <strong>
                                                        {analyticsStats.clicksLast30Days}
                                                    </strong>
                                                </div>
                                            </div>

                                            <div className="analytics-chart-container">
                                                <h4>CLICKS OVER TIME</h4>
                                                <ClicksChart data={dailyStats} />
                                            </div>
                                        </>
                                    )}
                            </div>
                        )}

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

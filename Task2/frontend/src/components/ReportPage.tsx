import React, { useEffect, useState } from 'react';
import { useAuth } from '../useAuth';

const API_URL = process.env.REACT_APP_API_URL || 'http://localhost:8000';

const normalizeDate = (value: string) => value.split('T')[0];

const ReportPage: React.FC = () => {
    const { authenticated, loading, login } = useAuth();

    const [downloading, setDownloading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const [startDate, setStartDate] = useState<string>('');
    const [endDate, setEndDate] = useState<string>('');

    const [minDate, setMinDate] = useState<string>('');
    const [maxDate, setMaxDate] = useState<string>('');

    // 📥 загрузка min/max дат
    useEffect(() => {
        if (!authenticated) return;

        let cancelled = false;

        const loadDates = async () => {
            try {
                const res = await fetch(`${API_URL}/api/reports/dates`, {
                    credentials: 'include',
                });

                if (res.status === 401) {
                    // маленькая задержка → шанс, что cookie докатится
                    setTimeout(loadDates, 300);
                    return;
                }

                if (!res.ok) throw new Error('Failed to load date range');

                const data = await res.json();

                if (cancelled) return;

                const min = normalizeDate(data.minDate);
                const max = normalizeDate(data.maxDate);

                setMinDate(min);
                setMaxDate(max);

                setStartDate(min);
                setEndDate(max);
            } catch {
                if (!cancelled) {
                    setError('Failed to load available date range');
                }
            }
        };

        loadDates();

        return () => {
            cancelled = true;
        };
    }, [authenticated]);

    const downloadReport = async () => {
        try {
            setDownloading(true);
            setError(null);

            const params = new URLSearchParams();

            if (startDate) params.append('startDate', startDate);
            if (endDate) params.append('endDate', endDate);

            const response = await fetch(
                `${API_URL}/api/reports?${params.toString()}`,
                {
                    credentials: 'include',
                }
            );

            if (response.status === 401) {
                login();
                return;
            }

            if (!response.ok) {
                throw new Error('Failed to fetch report');
            }

            const blob = await response.blob();
            const url = window.URL.createObjectURL(blob);

            const a = document.createElement('a');
            a.href = url;
            a.download = 'report.csv';
            a.click();

            window.URL.revokeObjectURL(url);
        } catch (err) {
            setError(err instanceof Error ? err.message : 'An error occurred');
        } finally {
            setDownloading(false);
        }
    };

    if (loading) return <div>Loading...</div>;

    if (!authenticated) {
        return (
            <div className="flex flex-col items-center justify-center min-h-screen bg-gray-100">
                <button
                    onClick={login}
                    className="px-4 py-2 bg-blue-500 text-white rounded hover:bg-blue-600"
                >
                    Login
                </button>
            </div>
        );
    }

    return (
        <div className="flex flex-col items-center justify-center min-h-screen bg-gray-100">
            <div className="p-8 bg-white rounded-lg shadow-md w-[420px]">

                <h1 className="text-2xl font-bold mb-6">Usage Reports</h1>

                {/* 📅 DATE PICKERS */}
                <div className="flex flex-col gap-3 mb-4">

                    <label className="text-sm font-medium">
                        Start date (min: {minDate})
                    </label>
                    <input
                        type="date"
                        value={startDate}
                        min={minDate}
                        max={endDate || maxDate}
                        onChange={(e) => setStartDate(e.target.value)}
                        className="border p-2 rounded"
                    />

                    <label className="text-sm font-medium">
                        End date (max: {maxDate})
                    </label>
                    <input
                        type="date"
                        value={endDate}
                        min={startDate || minDate}
                        max={maxDate}
                        onChange={(e) => setEndDate(e.target.value)}
                        className="border p-2 rounded"
                    />
                </div>

                {/* BUTTON */}
                <button
                    onClick={downloadReport}
                    disabled={downloading}
                    className={`px-4 py-2 bg-blue-500 text-white rounded hover:bg-blue-600 w-full ${
                        downloading ? 'opacity-50 cursor-not-allowed' : ''
                    }`}
                >
                    {downloading ? 'Generating Report...' : 'Download Report'}
                </button>

                {/* ERROR */}
                {error && (
                    <div className="mt-4 p-4 bg-red-100 text-red-700 rounded">
                        {error}
                    </div>
                )}
            </div>
        </div>
    );
};

export default ReportPage;
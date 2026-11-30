import { useEffect, useState } from 'react';
import api from '../api/client';

const CATEGORIES = [
    { value: '', label: 'All Categories' },
    { value: 0, label: 'Conference' },
    { value: 1, label: 'Workshop' },
    { value: 2, label: 'Webinar' },
    { value: 3, label: 'Hackathon' },
    { value: 4, label: 'Cultural' },
    { value: 5, label: 'Training' },
];

export default function BrowseEvents() {
    const [events, setEvents] = useState([]);
    const [category, setCategory] = useState('');
    const [search, setSearch] = useState('');
    const [loading, setLoading] = useState(true);
    const [feedback, setFeedback] = useState({ type: '', text: '' });

    const fetchEvents = async () => {
        setLoading(true);
        try {
            const params = {};
            if (category !== '') params.category = category;
            if (search.trim()) params.search = search.trim();
            const { data } = await api.get('/events', { params });
            setEvents(data);
        } catch {
            setFeedback({ type: 'error', text: 'Failed to load events.' });
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchEvents();
    }, [category]);

    const handleBook = async (eventId) => {
        setFeedback({ type: '', text: '' });
        try {
            const { data } = await api.post(`/bookings/event/${eventId}`);
            setFeedback({ type: 'success', text: data.message });
            fetchEvents();
        } catch (err) {
            setFeedback({
                type: 'error',
                text: err.response?.data?.message || 'Booking failed.',
            });
        }
    };

    return (
        <div className="max-w-6xl mx-auto p-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-6">
                <h1 className="text-2xl font-bold text-slate-800">Upcoming Events</h1>
                <div className="flex gap-2">
                    <input
                        type="text"
                        placeholder="Search title or location..."
                        value={search}
                        onChange={(e) => setSearch(e.target.value)}
                        onKeyDown={(e) => e.key === 'Enter' && fetchEvents()}
                        className="border border-slate-300 rounded-lg px-3 py-1.5 text-sm bg-white"
                    />
                    <select
                        value={category}
                        onChange={(e) => setCategory(e.target.value)}
                        className="border border-slate-300 rounded-lg px-3 py-1.5 text-sm bg-white"
                    >
                        {CATEGORIES.map((c) => (
                            <option key={c.label} value={c.value}>
                                {c.label}
                            </option>
                        ))}
                    </select>
                    <button
                        onClick={fetchEvents}
                        className="bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-1.5 rounded-lg text-sm font-medium cursor-pointer"
                    >
                        Search
                    </button>
                </div>
            </div>

            {feedback.text && (
                <div
                    className={`mb-5 p-3 rounded-lg text-sm border ${
                        feedback.type === 'success'
                            ? 'bg-emerald-50 text-emerald-800 border-emerald-200'
                            : 'bg-red-50 text-red-700 border-red-200'
                    }`}
                >
                    {feedback.text}
                </div>
            )}

            {loading ? (
                <p className="text-slate-500">Loading events...</p>
            ) : events.length === 0 ? (
                <div className="bg-white rounded-xl border border-slate-200 p-8 text-center text-slate-500">
                    No published events found.
                </div>
            ) : (
                <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
                    {events.map((ev) => (
                        <div
                            key={ev.id}
                            className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 flex flex-col justify-between"
                        >
                            <div>
                                <div className="flex items-center justify-between mb-2">
                  <span className="text-xs font-semibold px-2.5 py-0.5 rounded-full bg-indigo-50 text-indigo-700">
                    {ev.category}
                  </span>
                                    <span
                                        className={`text-xs font-medium ${
                                            ev.availableSeats > 0 ? 'text-emerald-600' : 'text-amber-600'
                                        }`}
                                    >
                    {ev.availableSeats > 0
                        ? `${ev.availableSeats} / ${ev.capacity} seats left`
                        : 'Full (Waitlist open)'}
                  </span>
                                </div>
                                <h2 className="text-lg font-bold text-slate-800">{ev.title}</h2>
                                <p className="text-sm text-slate-600 mt-1 line-clamp-2">{ev.description}</p>
                                <div className="mt-4 space-y-1 text-xs text-slate-500">
                                    <p>Location: {ev.location}</p>
                                    <p>Starts: {new Date(ev.startDateTime).toLocaleString()}</p>
                                    <p>Ends: {new Date(ev.endDateTime).toLocaleString()}</p>
                                </div>
                            </div>

                            <button
                                onClick={() => handleBook(ev.id)}
                                className={`mt-5 w-full py-2 rounded-lg text-sm font-medium text-white cursor-pointer ${
                                    ev.availableSeats > 0
                                        ? 'bg-indigo-600 hover:bg-indigo-700'
                                        : 'bg-amber-600 hover:bg-amber-700'
                                }`}
                            >
                                {ev.availableSeats > 0 ? 'Book Seat' : 'Join Waitlist'}
                            </button>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}
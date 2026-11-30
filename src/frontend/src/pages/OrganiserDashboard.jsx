import { useEffect, useState } from 'react';
import api from '../api/client';

const INITIAL_FORM = {
    title: '',
    description: '',
    category: 0,
    location: '',
    startDateTime: '',
    endDateTime: '',
    capacity: 50,
};

export default function OrganiserDashboard() {
    const [events, setEvents] = useState([]);
    const [summary, setSummary] = useState(null);
    const [form, setForm] = useState(INITIAL_FORM);
    const [feedback, setFeedback] = useState({ type: '', text: '' });

    const loadData = async () => {
        try {
            const [evRes, repRes] = await Promise.all([
                api.get('/events/manage'),
                api.get('/reports/dashboard'),
            ]);
            setEvents(evRes.data);
            setSummary(repRes.data);
        } catch {
            setFeedback({ type: 'error', text: 'Failed to load organiser data.' });
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleCreate = async (e) => {
        e.preventDefault();
        setFeedback({ type: '', text: '' });
        try {
            await api.post('/events', {
                ...form,
                category: Number(form.category),
                capacity: Number(form.capacity),
                startDateTime: new Date(form.startDateTime).toISOString(),
                endDateTime: new Date(form.endDateTime).toISOString(),
            });
            setForm(INITIAL_FORM);
            setFeedback({ type: 'success', text: 'Event created as Draft. Click Publish to make it live.' });
            loadData();
        } catch (err) {
            setFeedback({ type: 'error', text: err.response?.data?.message || 'Failed to create event.' });
        }
    };

    const handleAction = async (id, action) => {
        try {
            if (action === 'delete') await api.delete(`/events/${id}`);
            else await api.patch(`/events/${id}/${action}`);
            setFeedback({ type: 'success', text: `Event ${action} successful.` });
            loadData();
        } catch (err) {
            setFeedback({ type: 'error', text: err.response?.data?.message || `Failed to ${action} event.` });
        }
    };

    return (
        <div className="max-w-6xl mx-auto p-6 space-y-8">
            <h1 className="text-2xl font-bold text-slate-800">Organiser Panel</h1>

            {summary && (
                <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                    {[
                        ['Total Events', summary.totalEvents],
                        ['Published', summary.publishedEvents],
                        ['Confirmed Bookings', summary.totalConfirmedBookings],
                        ['Active Waitlist', summary.activeWaitlistCount],
                    ].map(([label, val]) => (
                        <div key={label} className="bg-white rounded-xl border border-slate-200 p-4">
                            <p className="text-xs text-slate-500">{label}</p>
                            <p className="text-2xl font-bold text-slate-800 mt-1">{val}</p>
                        </div>
                    ))}
                </div>
            )}

            {feedback.text && (
                <div
                    className={`p-3 rounded-lg text-sm border ${
                        feedback.type === 'success'
                            ? 'bg-emerald-50 text-emerald-800 border-emerald-200'
                            : 'bg-red-50 text-red-700 border-red-200'
                    }`}
                >
                    {feedback.text}
                </div>
            )}

            {/* Create Event Form */}
            <form onSubmit={handleCreate} className="bg-white rounded-xl border border-slate-200 p-6 space-y-4">
                <h2 className="text-lg font-semibold text-slate-800">Create New Event</h2>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <input
                        required
                        placeholder="Event Title"
                        value={form.title}
                        onChange={(e) => setForm({ ...form, title: e.target.value })}
                        className="border border-slate-300 rounded-lg px-3 py-2 text-sm"
                    />
                    <select
                        value={form.category}
                        onChange={(e) => setForm({ ...form, category: e.target.value })}
                        className="border border-slate-300 rounded-lg px-3 py-2 text-sm"
                    >
                        <option value={0}>Conference</option>
                        <option value={1}>Workshop</option>
                        <option value={2}>Webinar</option>
                        <option value={3}>Hackathon</option>
                        <option value={4}>Cultural</option>
                        <option value={5}>Training</option>
                    </select>
                    <input
                        required
                        placeholder="Location (e.g., Bengaluru / Online)"
                        value={form.location}
                        onChange={(e) => setForm({ ...form, location: e.target.value })}
                        className="border border-slate-300 rounded-lg px-3 py-2 text-sm"
                    />
                    <input
                        required
                        type="number"
                        min={1}
                        placeholder="Capacity"
                        value={form.capacity}
                        onChange={(e) => setForm({ ...form, capacity: e.target.value })}
                        className="border border-slate-300 rounded-lg px-3 py-2 text-sm"
                    />
                    <div>
                        <label className="block text-xs text-slate-500 mb-1">Start Date & Time</label>
                        <input
                            required
                            type="datetime-local"
                            value={form.startDateTime}
                            onChange={(e) => setForm({ ...form, startDateTime: e.target.value })}
                            className="w-full border border-slate-300 rounded-lg px-3 py-2 text-sm"
                        />
                    </div>
                    <div>
                        <label className="block text-xs text-slate-500 mb-1">End Date & Time</label>
                        <input
                            required
                            type="datetime-local"
                            value={form.endDateTime}
                            onChange={(e) => setForm({ ...form, endDateTime: e.target.value })}
                            className="w-full border border-slate-300 rounded-lg px-3 py-2 text-sm"
                        />
                    </div>
                </div>
                <textarea
                    required
                    rows={2}
                    placeholder="Event Description"
                    value={form.description}
                    onChange={(e) => setForm({ ...form, description: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg px-3 py-2 text-sm"
                />
                <button
                    type="submit"
                    className="bg-indigo-600 hover:bg-indigo-700 text-white px-5 py-2 rounded-lg text-sm font-medium cursor-pointer"
                >
                    Create Draft Event
                </button>
            </form>

            {/* Managed Events Table */}
            <div className="bg-white rounded-xl border border-slate-200 p-6">
                <h2 className="text-lg font-semibold text-slate-800 mb-4">Managed Events</h2>
                <div className="overflow-x-auto">
                    <table className="w-full text-sm text-left">
                        <thead className="bg-slate-50 text-slate-600 border-b">
                        <tr>
                            <th className="py-2.5 px-3">Title</th>
                            <th className="py-2.5 px-3">Category</th>
                            <th className="py-2.5 px-3">Seats</th>
                            <th className="py-2.5 px-3">Status</th>
                            <th className="py-2.5 px-3 text-right">Actions</th>
                        </tr>
                        </thead>
                        <tbody className="divide-y">
                        {events.map((ev) => (
                            <tr key={ev.id}>
                                <td className="py-2.5 px-3 font-medium text-slate-800">{ev.title}</td>
                                <td className="py-2.5 px-3 text-slate-600">{ev.category}</td>
                                <td className="py-2.5 px-3 text-slate-600">
                                    {ev.confirmedBookings} / {ev.capacity}
                                </td>
                                <td className="py-2.5 px-3">
                    <span className="px-2 py-0.5 rounded-full text-xs font-medium bg-slate-100 text-slate-700">
                      {ev.status}
                    </span>
                                </td>
                                <td className="py-2.5 px-3 text-right space-x-3">
                                    {ev.status === 'Draft' && (
                                        <button
                                            onClick={() => handleAction(ev.id, 'publish')}
                                            className="text-emerald-600 hover:underline text-xs font-medium cursor-pointer"
                                        >
                                            Publish
                                        </button>
                                    )}
                                    {ev.status !== 'Cancelled' && (
                                        <button
                                            onClick={() => handleAction(ev.id, 'cancel')}
                                            className="text-amber-600 hover:underline text-xs font-medium cursor-pointer"
                                        >
                                            Cancel
                                        </button>
                                    )}
                                    <button
                                        onClick={() => handleAction(ev.id, 'delete')}
                                        className="text-red-600 hover:underline text-xs font-medium cursor-pointer"
                                    >
                                        Delete
                                    </button>
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    );
}
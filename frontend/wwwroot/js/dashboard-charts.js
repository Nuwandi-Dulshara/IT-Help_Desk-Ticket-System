(function () {
    'use strict';

    window.initHelpDeskCharts = function (chartData) {
        if (typeof Chart === 'undefined' || !chartData) return;

        Chart.defaults.font.family = "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif";
        Chart.defaults.color = '#64748B';

        // 1. Ticket Status Distribution (Doughnut)
        const statusEl = document.getElementById('statusDistributionChart');
        if (statusEl && chartData.statusLabels) {
            new Chart(statusEl, {
                type: 'doughnut',
                data: {
                    labels: chartData.statusLabels,
                    datasets: [{
                        data: chartData.statusCounts,
                        backgroundColor: ['#2563EB', '#7C3AED', '#EA580C', '#059669', '#64748B', '#DC2626'],
                        borderWidth: 2,
                        borderColor: '#FFFFFF',
                        hoverOffset: 6
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    cutout: '64%',
                    plugins: {
                        legend: {
                            position: 'bottom',
                            labels: { usePointStyle: true, padding: 16, font: { size: 12.5 } }
                        }
                    }
                }
            });
        }

        // 2. Ticket Priority Distribution (Bar)
        const priorityEl = document.getElementById('priorityDistributionChart');
        if (priorityEl && chartData.priorityLabels) {
            new Chart(priorityEl, {
                type: 'bar',
                data: {
                    labels: chartData.priorityLabels,
                    datasets: [{
                        label: 'Tickets',
                        data: chartData.priorityCounts,
                        backgroundColor: ['#16A34A', '#CA8A04', '#EA580C', '#DC2626'],
                        borderRadius: 6,
                        maxBarThickness: 44
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#E2E8F0' } },
                        x: { grid: { display: false } }
                    }
                }
            });
        }

        // 3. Weekly Ticket Activity (Line)
        const weeklyEl = document.getElementById('weeklyActivityChart');
        if (weeklyEl && chartData.weeklyLabels) {
            new Chart(weeklyEl, {
                type: 'line',
                data: {
                    labels: chartData.weeklyLabels,
                    datasets: [
                        {
                            label: 'Created',
                            data: chartData.weeklyCreated,
                            borderColor: '#2563EB',
                            backgroundColor: 'rgba(37, 99, 235, 0.10)',
                            fill: true,
                            tension: 0.32,
                            pointRadius: 4,
                            pointBackgroundColor: '#2563EB'
                        },
                        {
                            label: 'Resolved',
                            data: chartData.weeklyResolved,
                            borderColor: '#059669',
                            backgroundColor: 'rgba(5, 150, 105, 0.08)',
                            fill: true,
                            tension: 0.32,
                            pointRadius: 4,
                            pointBackgroundColor: '#059669'
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            position: 'top',
                            align: 'end',
                            labels: { usePointStyle: true, boxWidth: 8 }
                        }
                    },
                    scales: {
                        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#E2E8F0' } },
                        x: { grid: { display: false } }
                    }
                }
            });
        }

        // 4. Tickets by Category (Horizontal Bar)
        const categoryEl = document.getElementById('categoryDistributionChart');
        if (categoryEl && chartData.categoryLabels) {
            new Chart(categoryEl, {
                type: 'bar',
                data: {
                    labels: chartData.categoryLabels,
                    datasets: [{
                        label: 'Tickets',
                        data: chartData.categoryCounts,
                        backgroundColor: '#0284C7',
                        borderRadius: 6,
                        maxBarThickness: 26
                    }]
                },
                options: {
                    indexAxis: 'y',
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        x: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#E2E8F0' } },
                        y: { grid: { display: false } }
                    }
                }
            });
        }

        // 5. Technician Workload (Admin Only - Stacked Bar)
        const workloadEl = document.getElementById('technicianWorkloadChart');
        if (workloadEl && chartData.technicianNames) {
            new Chart(workloadEl, {
                type: 'bar',
                data: {
                    labels: chartData.technicianNames,
                    datasets: [
                        {
                            label: 'Assigned / In Progress',
                            data: chartData.technicianActiveCounts,
                            backgroundColor: '#2563EB',
                            borderRadius: 6,
                            maxBarThickness: 38
                        },
                        {
                            label: 'Resolved',
                            data: chartData.technicianResolvedCounts,
                            backgroundColor: '#059669',
                            borderRadius: 6,
                            maxBarThickness: 38
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            position: 'top',
                            align: 'end',
                            labels: { usePointStyle: true, boxWidth: 8 }
                        }
                    },
                    scales: {
                        x: { stacked: false, grid: { display: false } },
                        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: '#E2E8F0' } }
                    }
                }
            });
        }
    };
})();


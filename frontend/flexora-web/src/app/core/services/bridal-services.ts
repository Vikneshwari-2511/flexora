export const bridalGroups = [
  {
    name: 'Makeup',
    options: [
      'Bridal styling',
      'HD bridal makeup',
      'Airbrush makeup',
      'Reception makeup',
      'Engagement makeup',
      'Party makeup',
      'Trial session',
    ],
  },
  {
    name: 'Hairstyling',
    options: ['Floral bun', 'Jasmine braid', 'Soft curls', 'Textured updo', 'Half-up waves'],
  },
  {
    name: 'Kids’ makeup',
    options: ['Light party look', 'Dance recital makeup', 'Flower girl styling', 'Festive look'],
  },
];

// Keep the category visible in existing booking, enquiry and export records.
export function serviceGroup(name: string) {
  return (
    bridalGroups.find((g) => name.startsWith(g.name + ' · ') || g.options.includes(name))?.name ??
    'Other'
  );
}

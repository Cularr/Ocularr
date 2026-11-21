import { Creator } from 'Series/Series';

function getCreatorNames(creators: Creator[], role: 'story' | 'art') {
  return creators
    .filter((c) => c.roles.includes(role) || c.roles.includes('storyAndArt'))
    .map((c) => c.name);
}

export function getMainCreatorNames(creators: Creator[]) {
  return [
    ...new Set([
      ...getCreatorNames(creators, 'story'),
      ...getCreatorNames(creators, 'art'),
    ]),
  ];
}

export function formatCreatorNames(names: string[]) {
  return names.length > 1 ? `${names[0]} +${names.length - 1}` : names[0];
}

export default getCreatorNames;

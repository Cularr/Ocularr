import React from 'react';
import DelayProfileItem from 'Settings/Profiles/Delay/DelayProfileItem';
import { DelayProfileItem as DelayProfileItemType } from 'Settings/Profiles/Delay/useDelayProfiles';

interface TagDetailsDelayProfileProps {
  items: DelayProfileItemType[];
}

function TagDetailsDelayProfile({ items }: TagDetailsDelayProfileProps) {
  return (
    <div>
      {items.map((item) => (
        <DelayProfileItem key={item.protocol} {...item} />
      ))}
    </div>
  );
}

export default TagDetailsDelayProfile;

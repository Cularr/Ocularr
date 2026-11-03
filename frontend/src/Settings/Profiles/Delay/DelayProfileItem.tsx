import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import getDelay from './getDelay';

interface DelayProfileItemProps {
  name: string;
  allowed: boolean;
  delay: number;
}

function DelayProfileItem({ name, allowed, delay }: DelayProfileItemProps) {
  return (
    <Label kind={allowed ? kinds.INFO : kinds.DANGER}>
      {name}: {getDelay(allowed, delay)}
    </Label>
  );
}

export default DelayProfileItem;

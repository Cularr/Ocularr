import translate from 'Utilities/String/translate';
import { PluginState } from '../usePlugins';

const stateTranslationKeys: Record<PluginState, string> = {
  loaded: 'PluginStateLoaded',
  failedToLoad: 'PluginStateFailedToLoad',
  missing: 'PluginStateMissing',
};

function getPluginStateLabel(state: PluginState) {
  return translate(stateTranslationKeys[state]);
}

export default getPluginStateLabel;
